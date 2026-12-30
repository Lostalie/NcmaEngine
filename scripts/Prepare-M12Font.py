"""Regenerate the checked-in M12 typeface with fonttools 4.58.5 and Noto Sans SC.

Source https://github.com/google/fonts/tree/main/ofl/notosanssc
Pass the downloaded NotoSansSC[wght].ttf and a new output path. No downloads
or system fonts are used when building or running either sample.
"""
from hashlib import sha256
from io import BytesIO
from pathlib import Path
import sys

from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont

original = Path(sys.argv[1]).read_bytes()
if sha256(original).hexdigest() != "a3041811a78c361b1de50f953c805e0244951c21c5bd412f7232ef0d899af0da":
    raise ValueError("Unexpected source, check the upstream revision and licence")

font = TTFont(BytesIO(original), recalcTimestamp=False)
wanted = set(range(32, 256))
for first in range(0xa1, 0xf8):
    for second in range(0xa1, 0xff):
        wanted.update(map(ord, bytes([first, second]).decode("gb2312", "ignore")))
for start, end in ((0x2000, 0x206f), (0x2190, 0x21ff), (0x2460, 0x24ff),
                   (0x2500, 0x26ff), (0x3000, 0x303f), (0xff01, 0xffef)):
    wanted.update(range(start, end + 1))
wanted.update(map(ord, "〇珀琥薄荷锚曦焱鑫璟瑜睿祎梓轩宸翊熙昊桐玥钰霖"))
options = subset.Options()
options.name_IDs = ["*"]
options.name_languages = ["*"]
options.hinting = False
options.layout_features = ["kern", "liga", "locl"]
worker = subset.Subsetter(options)
worker.populate(unicodes=wanted)
worker.subset(font)
font = instantiateVariableFont(font, {"wght": 480}, inplace=True)
names = font["name"]
for key, value in {1: "Harbor SC", 2: "Regular", 3: "Harbor SC 1.0",
                   4: "Harbor SC Regular", 5: "Version 1.0", 6: "HarborSC-Regular",
                   16: "Harbor SC", 17: "Regular"}.items():
    names.removeNames(nameID=key)
    names.setName(value, key, 3, 1, 0x409)
font.recalcTimestamp = False
output = BytesIO()
font.save(output)
data = output.getvalue()
with Path(sys.argv[2]).open("xb") as target:
    target.write(data)
print(len(font.getBestCmap()), len(data), sha256(data).hexdigest())
