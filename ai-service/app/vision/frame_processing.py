
import cv2
import numpy as np


class FrameProcessingError(ValueError):
    """Raised when an invalid image frame is provided."""

#goruntunun gecerli olup olmadigini kontrol eder
def validate_frame(frame: np.ndarray) -> None:
    if not isinstance(frame, np.ndarray):
        raise FrameProcessingError("Frame must be a NumPy array.")

    if frame.size == 0:
        raise FrameProcessingError("Frame cannot be empty.")

    if frame.ndim != 3 or frame.shape[2] != 3:
        raise FrameProcessingError(
            "Frame must contain three color channels."
        )

    if frame.dtype != np.uint8:
        raise FrameProcessingError(
            "Frame data type must be uint8."
        )

#mediapipe icin renk donusumu yapar
def bgr_to_rgb(frame: np.ndarray) -> np.ndarray:
    validate_frame(frame)
    return cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)

#goruntuyu gri tonlamaya donusturur (parlaklik ve bulaniklik kontrolleri)
def bgr_to_grayscale(frame: np.ndarray) -> np.ndarray:
    validate_frame(frame)
    return cv2.cvtColor(frame, cv2.COLOR_BGR2GRAY)
