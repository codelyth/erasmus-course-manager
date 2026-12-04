
import cv2

from app.vision.camera import Camera, CameraError


def main() -> None:
    try:
        with Camera() as camera:
            print("Camera opened successfully.")
            print("Press Q or ESC to exit.")

            first_frame = True

            while True:
                frame = camera.read()

                if first_frame:
                    print(f"Frame Shape: {frame.shape}")
                    print(f"Data Type: {frame.dtype}")
                    first_frame = False

                preview = cv2.flip(frame, 1) #goruntuyu yatay aynalar
                cv2.imshow("Camera Preview", preview)

                key = cv2.waitKey(1) & 0xFF

                if key in (ord("q"), 27):
                    break

    except CameraError as error:
        print(f"Camera Error: {error}")

    finally:
        cv2.destroyAllWindows()

    print("Camera preview ended.")


if __name__ == "__main__":
    main()
