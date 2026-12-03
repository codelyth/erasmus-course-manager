using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;

namespace Ecm.UiChecks;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        if (!Environment.UserInteractive)
        {
            Console.Error.WriteLine("Run the UI checks in an interactive Windows desktop session.");
            return 2;
        }
        string? Value(string key)
        {
            int index = Array.IndexOf(args, key);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }
        string output = Path.GetFullPath(Value("--output") ?? Path.Combine(
            Path.GetTempPath(), "EcmUiChecks", DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..8]));
        Directory.CreateDirectory(output);
        TestStorage.RunRoot = Path.Combine(output, "isolated-test-run");
        var host = new Form
        {
            Text = "Erasmus Course Manager - UI Test Runner",
            Width = 650, Height = 150, StartPosition = FormStartPosition.Manual,
            Location = new Point(20, 20)
        };
        var label = new Label { Dock = DockStyle.Fill, Padding = new Padding(12), Text = "Preparing UI checks..." };
        host.Controls.Add(label);
        var results = new List<ScenarioResult>();
        using var driver = new UiDriver(host, output, args.Contains("--slow"));
        string source = Path.GetFullPath(Value("--source") ?? Path.Combine(AppContext.BaseDirectory, "../../../../ErasmusCourseManager.WinForms"));
        WriteSourceManifest(source, output);
        int exitCode = 1;
        string status = "RUNNING";
        using var timeout = new System.Threading.Timer(_ =>
        {
            Console.Error.WriteLine("Global timeout after 25 minutes. Inspect the partial report.");
            Environment.Exit(3);
        }, null, TimeSpan.FromMinutes(25), Timeout.InfiniteTimeSpan);
        host.FormClosing += (_, e) => { if (status == "RUNNING") e.Cancel = true; };
        Application.ThreadException += (_, e) =>
        {
            driver.Result.Actions.Add("UNHANDLED UI EXCEPTION: " + e.Exception);
            // Fail the next driver operation rather than allowing a false pass.
            driver.ReportUnhandled(e.Exception);
        };
        host.Shown += async (_, _) =>
        {
            var scenarios = new Scenarios(driver).All;
            string? filter = Value("--scenario");
            var selected = scenarios.Where(s => filter is null || s.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();
            try
            {
                if (selected.Count == 0) throw new InvalidOperationException("No scenario matches the requested filter.");
                WriteReports(output, status, results, filter);
                foreach (var scenario in selected)
                {
                    var result = new ScenarioResult { Name = scenario.Name };
                    results.Add(result); driver.Result = result;
                    label.Text = $"Running {scenario.Name}\nTest data is isolated. Do not interact with the test windows.";
                    Console.WriteLine("\nSCENARIO: " + scenario.Name);
                    var clock = Stopwatch.StartNew();
                    TestStorage.Begin(scenario.Name);
                    try
                    {
                        await scenario.Run();
                        result.Status = "PASS";
                    }
                    catch (Exception ex)
                    {
                        result.Status = "FAIL";
                        result.Error = ex.ToString();
                        Console.WriteLine("  FAILED: " + ex.Message);
                        foreach (var form in Application.OpenForms.Cast<Form>().Where(f => f != host && f.Visible).ToArray())
                            driver.Snapshot(form, "failure-" + form.GetType().Name);
                    }
                    finally
                    {
                        result.Seconds = clock.Elapsed.TotalSeconds;
                        WriteReports(output, status, results, filter);
                    }
                    await driver.Cleanup();
                }
                exitCode = results.All(r => r.Status == "PASS") ? 0 : 1;
                status = exitCode == 0 ? "PASS" : "FAIL";
            }
            catch (Exception ex)
            {
                status = "ABORTED"; exitCode = 2;
                results.Add(new ScenarioResult { Name = "Runner", Status = "FAIL", Error = ex.ToString() });
                Console.Error.WriteLine(ex);
            }
            finally
            {
                WriteReports(output, status, results, filter);
                Console.WriteLine($"\nUI result: {status}. {results.Count(r => r.Status == "PASS")}/{results.Count} scenarios passed.");
                Console.WriteLine($"Assertions: {results.Sum(r => r.Checks.Count(c => c.Passed))} passed, {results.Sum(r => r.Checks.Count(c => !c.Passed))} failed.");
                Console.WriteLine("Report: " + Path.Combine(output, "ui-report.html"));
                host.Close();
            }
        };
        Application.Run(host);
        return exitCode;
    }

    private static void WriteSourceManifest(string source, string output)
    {
        var files = new List<object>();
        if (Directory.Exists(source))
        {
            foreach (var file in Directory.EnumerateFiles(source, "*.cs", SearchOption.AllDirectories)
                .Where(file => !Path.GetRelativePath(source, file).Split(Path.DirectorySeparatorChar)
                    .Any(part => part is "bin" or "obj")))
                files.Add(new { Path = Path.GetRelativePath(source, file), Sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))) });
        }
        File.WriteAllText(Path.Combine(output, "source-manifest.json"), JsonSerializer.Serialize(
            new { Source = source, GeneratedAt = DateTimeOffset.Now, Files = files }, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static void WriteReports(string output, string status, List<ScenarioResult> results, string? filter)
    {
        var options = new JsonSerializerOptions { WriteIndented = true };
        File.WriteAllText(Path.Combine(output, "ui-report.json"), JsonSerializer.Serialize(new
        {
            Status = status, GeneratedAt = DateTimeOffset.Now, SelectedFilter = filter,
            Method = "Actual WinForms source, visible forms, control property changes, PerformClick, native dialog responses",
            NotCovered = new[] { "Physical mouse/keyboard input", "External production process startup", "Pixel-perfect layout", "Multiple Windows DPI settings", "AI functionality" },
            TestDataDirectory = TestStorage.RunRoot, Scenarios = results
        }, options));
        string E(string value) => WebUtility.HtmlEncode(value);
        var html = new StringBuilder("<!doctype html><html lang='en'><meta charset='utf-8'><title>ECM UI Test Report</title><style>body{font:15px system-ui;max-width:1100px;margin:32px auto;padding:0 20px;color:#1c2738;background:#f5f7fb}article{background:white;padding:20px;margin:18px 0;border-radius:10px}.PASS{color:#17643e}.FAIL,.ABORTED{color:#a62334}pre{white-space:pre-wrap;overflow-wrap:anywhere;background:#eef1f6;padding:12px}img{max-width:100%;border:1px solid #ccc}li{margin:6px 0}</style>");
        html.Append($"<h1>Erasmus Course Manager UI Checks</h1><h2 class='{E(status)}'>{E(status)}</h2><p>{results.Count(r => r.Status == "PASS")} / {results.Count} scenarios passed. Filter: {E(filter ?? "All scenarios")}.</p>");
        html.Append("<p>These are real form/control integration checks. They do not prove physical input, pixel-perfect layout, external process startup, or untested DPI configurations. Screenshots are form renders of generated test data only.</p>");
        foreach (var result in results)
        {
            html.Append($"<article><h2 class='{E(result.Status)}'>{E(result.Name)}: {E(result.Status)}</h2><p>{result.Seconds:F1} seconds</p><ul>");
            foreach (var check in result.Checks)
                html.Append($"<li class='{(check.Passed ? "PASS" : "FAIL")}'>{(check.Passed ? "PASS" : "FAIL")}: {E(check.Name)}</li>");
            html.Append("</ul>");
            if (result.Error.Length > 0) html.Append("<pre>" + E(result.Error) + "</pre>");
            foreach (var image in result.Images) html.Append($"<p><img src='{E(image)}' alt='{E(result.Name)} form snapshot'></p>");
            html.Append("<details><summary>Actions and dialogs</summary><pre>" + E(string.Join("\n", result.Actions)) + "</pre></details></article>");
        }
        html.Append("</html>");
        File.WriteAllText(Path.Combine(output, "ui-report.html"), html.ToString());
    }
}
