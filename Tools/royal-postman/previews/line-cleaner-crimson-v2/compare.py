from export import Image, ImageDraw, ImageFont, font, put, root, variants
img=Image.new("RGBA",(1300,942),"#1e3472")
d=ImageDraw.Draw(img)
def text(x,y,t,n,c):
    f=ImageFont.truetype(str(font),n)
    d.text((x,y+4),t,font=f,fill='#131943',anchor='mm')
    d.text((x,y),t,font=f,fill=c,anchor='mm')
d.rectangle((0,492,1300,942),fill='#192960')
text(650,47,"MAGIC MAIL    /    LINE CLEANER",27,"#95dfff")
text(650,109,"Primeira vers\u00e3o",44,"#fff3cf")
text(650,554,"Tubo 30% mais curto",44,"#fff3cf")
for i,p in enumerate((root.with_name('line-cleaner-crimson-v1'),root)):
    for j,v in enumerate(variants):
        put(img, Image.open(p/(v+'-H.png')),333+634*j,302+445*i,526,10)
img.convert('RGB').save(root/'antes-e-depois.png')
