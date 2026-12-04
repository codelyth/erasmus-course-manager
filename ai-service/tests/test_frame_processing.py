
import numpy as np
import pytest

from app.vision.frame_processing import (
    FrameProcessingError,
    validate_frame,
    bgr_to_rgb,
    bgr_to_grayscale,
)


def test_validate_valid_frame():
    frame = np.zeros((480, 640, 3), dtype=np.uint8)
    validate_frame(frame)


def test_reject_non_array_frame():
    with pytest.raises(FrameProcessingError):
        validate_frame(None)


def test_reject_empty_frame():
    frame = np.empty((0, 0, 3), dtype=np.uint8)

    with pytest.raises(FrameProcessingError):
        validate_frame(frame)


def test_reject_invalid_channels():
    frame = np.zeros((480, 640), dtype=np.uint8)

    with pytest.raises(FrameProcessingError):
        validate_frame(frame)


def test_reject_invalid_data_type():
    frame = np.zeros((480, 640, 3), dtype=np.float32)

    with pytest.raises(FrameProcessingError):
        validate_frame(frame)


def test_bgr_to_rgb_conversion():
    frame = np.array([[[10, 20, 30]]], dtype=np.uint8)

    result = bgr_to_rgb(frame)

    assert result.tolist() == [[[30, 20, 10]]]


def test_grayscale_conversion():
    frame = np.full((480, 640, 3), 100, dtype=np.uint8)

    result = bgr_to_grayscale(frame)

    assert result.shape == (480, 640)
    assert result.dtype == np.uint8
    assert np.all(result == 100)


def test_conversion_preserves_original_frame():
    frame = np.array([[[10, 20, 30]]], dtype=np.uint8)
    original = frame.copy()

    bgr_to_rgb(frame)
    bgr_to_grayscale(frame)

    assert np.array_equal(frame, original)
