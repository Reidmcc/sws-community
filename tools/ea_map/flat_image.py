# Lay a plain exe out as it sits in memory (sections at their addresses), which is the form the map's tools read the
# target build in. For a build whose code isn't encrypted on disk (the Steam build of December 2026); an encrypted one is
# captured running, with mod/sws_dump.dll. Usage: flat_image.py <exe> <image to write>
import struct, sys

b = open(sys.argv[1], 'rb').read()
pe = struct.unpack_from('<I', b, 0x3c)[0]
n, opt = struct.unpack_from('<H', b, pe + 6)[0], struct.unpack_from('<H', b, pe + 20)[0]
size, head = struct.unpack_from('<II', b, pe + 24 + 56)
img = bytearray(size)
img[:head] = b[:head]
for i in range(n):
    vs, va, rs, rp = struct.unpack_from('<IIII', b, pe + 24 + opt + 40 * i + 8)
    d = b[rp:rp + min(vs, rs)]
    img[va:va + len(d)] = d
open(sys.argv[2], 'wb').write(img)
print('0x%x bytes -> %s' % (len(img), sys.argv[2]))
