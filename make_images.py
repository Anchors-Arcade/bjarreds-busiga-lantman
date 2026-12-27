# Makes the pictures of the site from the art of the game: python make_images.py "<game folder>"
import sys, os
from PIL import Image
g = sys.argv[1]; art = g + '/Assets/MainMenu/Art/'; res = g + '/Assets/MainMenu/Resources/'; shots = g + '/Temp/shots/'
def save(src, to, w, crop=None):
    if not os.path.exists(src): print('missing', src); return
    q = Image.open(src)
    if crop: q = q.crop(crop)
    if q.width > w: q = q.resize((w, round(q.height * w / q.width)), Image.LANCZOS)
    q.save('img/' + to, quality=84, method=6)
save(art + 'Bjarred.jpg', 'harbour.webp', 2208); save(g + '/Assets/School/Resources/Phone/BBL.png', 'icon.png', 256)
logo = Image.open(art + 'Logo.png').convert('RGBA')   # its top edge has the shadow of something that was cut away
for x in ((0, 0, 1210, 9), (1210, 0, 1280, 3), (1280, 0, logo.width, 9)): logo.paste((0, 0, 0, 0), x)
logo.resize((1000, 486), Image.LANCZOS).save('img/logo.webp', quality=84, method=6)
for c in ('Story', 'Sandbox', 'Survival', 'Christmas', 'Julafton', 'Bryggan'): save(art + 'Card' + c + '.png', 'mode-' + c.lower() + '.webp', 480)
for i in (2, 3): save(res + 'PicChapter%d.png' % i, 'chapter-%d.webp' % i, 1000)
for m in ('Sandbox', 'Hide', 'Props', 'Free'): save(res + 'PicMulti' + m + '.png', 'multi-' + m.lower() + '.webp', 620)
save(art + 'CardSaveSimon.png', 'mode-simon.webp', 480)
for n in ('town', 'school', 'phone', 'moose', 'night', 'yacht', 'shop', 'lab', 'hall'): save(shots + 'web-' + n + '.png', 'shot-' + n + '.webp', 1600)
for n in ('sandbox', 'story', 'simon', 'survival', 'christmas', 'julafton', 'bryggan'): save(shots + 'web-play-' + n + '.png', 'play-' + n + '.webp', 1280)
Image.open(art + 'Bjarred.jpg').convert('RGB').resize((1200, 675)).save('img/share.jpg', quality=85)
