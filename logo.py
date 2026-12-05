from PIL import Image, ImageDraw
S=1024
g=Image.new('RGB',(S,S))
d=ImageDraw.Draw(g)
for y in range(S):
    t=y/S; d.line([(0,y),(S,y)],fill=(int(124-60*t),int(77+10*t),int(255-40*t)))
m=Image.new('L',(S,S),0); ImageDraw.Draw(m).rounded_rectangle([40,40,984,984],220,fill=255)
im=Image.new('RGBA',(S,S)); im.paste(g,(0,0),m); d=ImageDraw.Draw(im)
d.polygon([(420,300),(420,724),(780,512)],fill='white')
for y,x in ((380,150),(512,110),(644,150)):
    for sx in (x,x+130):
        d.rounded_rectangle([sx,y-24,sx+85,y+24],24,fill=(255,214,70,255))
im.resize((256,256),Image.LANCZOS).save('logo.png')
im.save('logo.ico',sizes=[(16,16),(24,24),(32,32),(48,48),(64,64),(128,128),(256,256)])
