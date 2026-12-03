
from dataclasses import dataclass


@dataclass(frozen=True)
class Settings:
    service_name: str = "Erasmus Course Manager AI"
    version: str = "0.1.0"
    host: str = "127.0.0.1"
    port: int = 8765


settings = Settings()
