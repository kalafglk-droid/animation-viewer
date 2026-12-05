# عارض الانميشن

برنامج خفيف لويندوز يعرض ملحقات الأنيميشن شغالة، وتسحبها منه إلى كب كت.

## التنزيل
نزّل [AnimationViewer.exe](https://github.com/kalafglk-droid/animation-viewer/raw/main/dist/AnimationViewer.exe).
الرابط يعطيك دايماً آخر نسخة. وبعدها تحدّث من داخل البرنامج بزر **تحديث البرنامج**.

## للتطوير
- البناء: `sh build.sh` (يحتاج Mono).
- عند كل إصدار: ارفع رقم `AssemblyVersion` في `App.cs`، وابنِ، واكتب نفس الرقم في `dist/version.txt`، وأضف الجديد أول `CHANGELOG.txt`.

## صيغ الفيديو
الصيغ اللي ما يعرفها ويندوز يسوي لها البرنامج معاينة صغيرة بأداة [FFmpeg](https://ffmpeg.org)
(بناء [gyan.dev](https://github.com/GyanD/codexffmpeg)، رخصة GPL)، وينزّلها بعد موافقتك. الملف الأصلي ما يتغير.
