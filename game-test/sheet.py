# usage: sheet.py out/name columns picture...   Puts pictures side by side in out/name/sheet_<first>.jpg
import sys
from PIL import Image
folder, cols, names, W = sys.argv[1], int(sys.argv[2]), sys.argv[3:], 480
sheet = Image.new('RGB', (W * cols, W * -(-len(names) // cols)))
for k, n in enumerate(names):
    sheet.paste(Image.open(f'{folder}/{n}.jpg').resize((W, W)), (k % cols * W, k // cols * W))
sheet.save(f'{folder}/sheet_{names[0]}.jpg', quality=90)
