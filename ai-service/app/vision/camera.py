
import cv2
import numpy as np

from app.config import settings


class CameraError(RuntimeError):
    """Raised when a camera operation fails."""


class Camera:
    def __init__(
        self,
        index: int = settings.camera_index,
        width: int = settings.camera_width,
        height: int = settings.camera_height,
        fps: int = settings.camera_fps,
    ) -> None:
        self.index = index
        self.width = width
        self.height = height
        self.fps = fps
        self._capture: cv2.VideoCapture | None = None

    # Camera.open() kamera baglantisini baslat
    @property
    def is_open(self) -> bool:
        return (
            self._capture is not None
            and self._capture.isOpened()
        )

    def open(self) -> None:
        if self.is_open:
            return

        self.close()
        capture = cv2.VideoCapture(self.index)

        if not capture.isOpened():
            capture.release()
            raise CameraError("Unable to open the camera.")

        try:
            capture.set(cv2.CAP_PROP_FRAME_WIDTH, self.width)
            capture.set(cv2.CAP_PROP_FRAME_HEIGHT, self.height)
            capture.set(cv2.CAP_PROP_FPS, self.fps)
        except Exception:
            capture.release()
            raise

        self._capture = capture

    # Camera.read() kameradan bir frame al
    def read(self) -> np.ndarray:    #ndarray goruntuyu sayısal matris olarak dondur
        if self._capture is None or not self._capture.isOpened():
            raise CameraError("Camera is not open.")

        success, frame = self._capture.read()

        if not success or frame is None or frame.size == 0:
            raise CameraError("Unable to read a camera frame.")

        return frame

    # Camera.close() kamera kaynagini serbest birak
    def close(self) -> None:
        if self._capture is not None:
            self._capture.release()
            self._capture = None

    def __enter__(self) -> "Camera":
        self.open()
        return self

    def __exit__(self, exc_type, exc_value, traceback) -> None:
        self.close()
