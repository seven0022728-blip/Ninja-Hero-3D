"""Stage only the verified NinjaData from the private Hero10 phase 40 ZIP."""

import hashlib
import io
import os
import re
import shutil
import sys
import tempfile
from pathlib import Path
from urllib.error import HTTPError, URLError
from urllib.parse import urlsplit
from urllib.request import HTTPRedirectHandler, build_opener
from zipfile import BadZipFile, ZipFile

DATA_FILES = (
    "animacoes.zip",
    "catalogo.json",
    "hero10.json",
    "modelos.zip",
    "texturas_verificadas.json",
    "verificacao.json",
)
MAX_ARCHIVE_BYTES = 32 * 1024 * 1024


class NoRedirect(HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None


def download(url):
    parsed = urlsplit(url)
    if parsed.scheme != "https" or not parsed.hostname or parsed.username or parsed.password:
        raise ValueError("HERO10_ARCHIVE_URL deve ser uma URL HTTPS direta.")
    if any(c in url for c in "\r\n"):
        raise ValueError("HERO10_ARCHIVE_URL deve ocupar uma única linha.")

    try:
        with build_opener(NoRedirect()).open(url, timeout=60) as response:
            data = response.read(MAX_ARCHIVE_BYTES + 1)
    except HTTPError as error:
        raise ValueError(f"Falha no acesso ao ZIP privado (HTTP {error.code}).") from None
    except (URLError, OSError, ValueError):
        raise ValueError("Falha na conexão HTTPS com o armazenamento privado.") from None
    if len(data) > MAX_ARCHIVE_BYTES:
        raise ValueError("O ZIP privado excede 32 MiB.")
    return data


def stage(archive_bytes, expected_sha256):
    if hashlib.sha256(archive_bytes).hexdigest() != expected_sha256:
        raise ValueError("SHA-256 divergente para o ZIP da fase 40.")
    with ZipFile(io.BytesIO(archive_bytes)) as archive:
        names = archive.namelist()
        for name in DATA_FILES:
            if names.count(f"NinjaData/{name}") != 1:
                raise ValueError(f"NinjaData/{name} ausente ou duplicado no ZIP.")

        data_dir = Path(tempfile.mkdtemp(prefix="hero10-fase40-"))
        try:
            for name in DATA_FILES:
                with archive.open(f"NinjaData/{name}") as source, (data_dir / name).open("xb") as output:
                    shutil.copyfileobj(source, output)
        except Exception:
            shutil.rmtree(data_dir)
            raise
    return data_dir


def main():
    expected = os.environ.get("HERO10_ARCHIVE_SHA256", "").strip().lower()
    if not re.fullmatch(r"[0-9a-f]{64}", expected):
        print("Hero10 fase 40: configure HERO10_ARCHIVE_SHA256 com 64 dígitos hexadecimais.", file=sys.stderr)
        return 1
    try:
        data_dir = stage(download(os.environ.get("HERO10_ARCHIVE_URL", "")), expected)
    except ValueError as error:
        print(f"Hero10 fase 40: {error}", file=sys.stderr)
        return 1
    except (BadZipFile, OSError, RuntimeError):
        print("Hero10 fase 40: falha ao extrair a pasta privada no agente de build.", file=sys.stderr)
        return 1
    print(data_dir)
    return 0


if __name__ == "__main__":
    sys.exit(main())
