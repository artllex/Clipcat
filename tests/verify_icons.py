import ctypes
from ctypes import wintypes
import hashlib
import json
from pathlib import Path
import struct
import sys

kernel = ctypes.WinDLL('kernel32', use_last_error=True)
callback_type = ctypes.WINFUNCTYPE(wintypes.BOOL, ctypes.c_void_p, ctypes.c_void_p, ctypes.c_void_p, ctypes.c_ssize_t)
kernel.LoadLibraryExW.argtypes = [wintypes.LPCWSTR, ctypes.c_void_p, wintypes.DWORD]
kernel.LoadLibraryExW.restype = ctypes.c_void_p
kernel.EnumResourceNamesW.argtypes = [ctypes.c_void_p, ctypes.c_void_p, callback_type, ctypes.c_ssize_t]
kernel.FindResourceW.argtypes = [ctypes.c_void_p, ctypes.c_void_p, ctypes.c_void_p]
kernel.FindResourceW.restype = ctypes.c_void_p
kernel.LoadResource.argtypes = [ctypes.c_void_p, ctypes.c_void_p]
kernel.LoadResource.restype = ctypes.c_void_p
kernel.SizeofResource.argtypes = [ctypes.c_void_p, ctypes.c_void_p]
kernel.SizeofResource.restype = wintypes.DWORD
kernel.LockResource.argtypes = [ctypes.c_void_p]
kernel.LockResource.restype = ctypes.c_void_p
kernel.FreeLibrary.argtypes = [ctypes.c_void_p]

def icon_frames(path):
    data = Path(path).read_bytes()
    reserved, kind, count = struct.unpack_from('<HHH', data)
    assert reserved == 0 and kind == 1
    frames = []
    for index in range(count):
        width, height, _, _, _, _, size, offset = struct.unpack_from('<BBBBHHII', data, 6 + index * 16)
        frames.append({'size': [width or 256, height or 256], 'sha256': hashlib.sha256(data[offset:offset + size]).hexdigest()})
    return frames

def executable_icons(path):
    module = kernel.LoadLibraryExW(str(Path(path).resolve()), None, 2)
    if not module:
        raise ctypes.WinError(ctypes.get_last_error())
    hashes = []
    @callback_type
    def visit(handle, resource_type, name, parameter):
        resource = kernel.FindResourceW(handle, name, resource_type)
        size = kernel.SizeofResource(handle, resource)
        loaded = kernel.LoadResource(handle, resource)
        raw = ctypes.string_at(kernel.LockResource(loaded), size)
        hashes.append(hashlib.sha256(raw).hexdigest())
        return True
    try:
        if not kernel.EnumResourceNamesW(module, ctypes.c_void_p(3), visit, 0):
            raise ctypes.WinError(ctypes.get_last_error())
        return hashes
    finally:
        kernel.FreeLibrary(module)

source = icon_frames(sys.argv[1])
results = []
for executable in sys.argv[2:]:
    resources = executable_icons(executable)
    matches = [frame for frame in source if frame['sha256'] in resources]
    assert len(matches) == len(source), f'Icon differs in {executable}'
    results.append({'file': str(Path(executable).resolve()), 'matchingOriginalIconFrames': len(matches), 'sizes': [frame['size'] for frame in matches]})
print(json.dumps(results))
