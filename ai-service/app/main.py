
import uvicorn
from fastapi import FastAPI

from app.config import settings


app = FastAPI(
    title=settings.service_name,
    version=settings.version,
)


@app.get("/health")
def health() -> dict:
    return {
        "status": "ok",
        "service": settings.service_name,
        "version": settings.version,
        "face_auth_ready": False,
    }


if __name__ == "__main__":
    uvicorn.run(
        app,
        host=settings.host,
        port=settings.port,
    )
