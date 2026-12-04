
from dataclasses import dataclass


@dataclass(frozen=True)
class Settings:
    service_name: str = "Erasmus Course Manager AI"
    version: str = "0.1.0"
    host: str = "127.0.0.1"
    port: int = 8765
    camera_index: int = 0 #varsayılan kamera
    camera_width: int = 640 #görüntü genişliği
    camera_height: int = 480 #görüntü yüksekliği
    camera_fps: int = 30 #hedef saniyelik kare sayısı

settings = Settings()
