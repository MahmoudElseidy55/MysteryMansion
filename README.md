[تحميل اللعبة على itch.io](https://mahmoudelseidy55.itch.io/midnightmanor)

# Midnight Manor — لعبة تحقيق Top-Down في قصر (Unity 2022.3)

لعبة تحقيق من منظور علوي داخل قصر فخم: المحقق يدخل من الباب، يمشي بـ WASD/الأسهم،
يفحص الأدلة بـ E، يتكلم مع المشتبهين، يستخدم التلميحات، ثم يتهم عند مكتب الاتهام.
**صح = القضية التالية | غلط = إعادة القضية من البداية.**

- المشروع: `D:\UnityProjects\MysteryMansion` (على D)
- نسخة Windows (ملء الشاشة): `D:\UnityProjects\MysteryMansionBuild\MysteryMansion.exe`
- البديل الاحتياطي لم يُمس: `D:\UnityProjects\CrystalQuest` (منصات) — ونسخة التحقيق القديمة معزولة في `D:\UnityProjects\_OLD_KenneyDetective_REJECTED`
- الأرت: **Mystery Mansion Starter Pack** (Blaine Ritz / Winged Relay) — رخصة مجانية، موجودة في `Assets/ImportedCustomAssets/MysteryMansion/`

## القضايا (كل النصوص بالعربية، بخط Sakkal Majalla مع تشكيل عربي كامل)
- **القضية الأولى — العقد المفقود** (المكتبة): المشتبهون كريم (السائق)، عمر (كبير الخدم)، سامي (الضيف). الحل: **سامي**.
- **القضية الثانية — المخطوطة المفقودة** (الدراسة المقفلة): المشتبهون هوجو، وليد (المساعد)، سام. الحل: **وليد**.

- **القضية الثالثة — الشاي المسموم** (غرفة الطعام، جريمة قتل): المشتبهون ألبرت، فيكتور، جورج، هنري. الحل: **فيكتور**.

## طريقة اللعب
1. شاشة ملف القضية (Briefing) تظهر قبل كل قضية بتفاصيل الجريمة — زر «بدء التحقيق» يغلقها.
2. المشي: **WASD أو الأسهم** (المحقق يبدأ عند الباب الشمالي الغربي كأنه داخل للتو).
3. التفاعل: الاقتراب من أي شخص/دليل يعرض تنبيهاً «اضغط E: ...» — دوس **E** للفحص أو الكلام.
4. **تلميح** (زرار أو حرف H): تلميحات متسلسلة. **الأدلة** (زرار أو Tab): قائمة ما جمعته.
5. مكتب الاتهام في الركن الجنوبي الشرقي: اختر المذنب — خطأ = إعادة القضية من الصفر.
6. **ESC**: إيقاف مؤقت. الموسيقى الأجوائية تبدأ من القائمة الرئيسية مباشرة.

## خريطة الفولدرات (نفس تقسيمة Crystal Quest)
```
Assets/
  _Scenes/            MainMenu, Crime1, Crime2
  Art/                Animations, Player (frames المحقق), Environment/Furniture+Tiles,
                      Icons, UI Elements (+ خط Majalla), Projectiles, Enemies
  Audio/              Music (أجواء القضايا) + SFX + UI (click/win/lose jingles مولّدة)
  ImportedCustomAssets/MysteryMansion/   الباك الأصلي والرخصة
  Prefabs/            Player, Characters, Environment, Effects, Enemies, Projectiles, UI, Camera, Input, Management
  Scripts/            Managers (CaseManager/AudioManager/UIManager), Player (DetectiveController),
                      Characters (NPCSuspect), Environment (IInteractable/ClueHotspot/AccuseDesk),
                      UI (ArabicShaper/MainMenuUI), Editor (الـ Builder)
  Resources/  Settings/  TextMesh Pro/
```

## بنود المشروع وكيفية إثباتها
| البند | التنفيذ |
|---|---|
| تعدد المراحل | قضيتان: مكتبة ودراسة، أثاث وأدلة وشخصيات وحلول مختلفة |
| قوائم وواجهات | رئيسية (بدء/كيف ألعب/خروج)، Briefing، حوار، أدلة، اتهام، فوز/خسارة، إيقاف |
| أصول متماسكة | باك Mystery Mansion واحد: أرضيات باركيه ودامسك، أثاث قصر، UI خاصة، خط Majalla عربي |
| Prefabs | Detective, Suspect, ClueHotspot, AccuseDesk, Sparkle/Celebration/Dust/Flame |
| فيزياء 2D | حركة Top-Down بـ Rigidbody2D (بدون جاذبية) + حدود الغرفة + تصادمات أثاث + Trigger Zones للتفاعل + Tilemap للأرضية (مرئي) |
| أنيميشن | محقق بأربع اتجاهات: Idle/Walk/Inspect لكل اتجاه، ومشتبهون Idle(Talk) بتلفهم مواجهة للمحقق |
| سلوكيات | `DetectiveController`, `NPCSuspect` (حوارات تتغير مع أدلة معينة), `ClueHotspot`, `AccuseDesk`, `CaseManager` |
| صوت | موسيقى من القائمة، أجواء لكل قضية، SFX فحص/كلام/ورق، Jingles فوز (صاعدة) وخسارة (هابطة) مولّدة |
| إضاءة 2D | Global خافت + شمعدانات ومدفأة ومكتب وفانوس المحقق المتنقل |
| جزيئات | غبار عائم في نور اللمبات، Sparkle عند العثور على دليل، لهب مدفأة، احتفال عند الحل |
| حروف عربية | `ArabicShaper` يربط الحروف (Presentation Forms) — تحقق برمجياً مقابل مكتبة arabic-reshaper على كل النصوص |

## إعادة البناء والتشغيل
- فتح المشروع: Unity Hub ← Add ← `D:\UnityProjects\MysteryMansion` ← Open ← مشهد `Assets/_Scenes/MainMenu` ← Play.
- إعادة توليد المشروع: قائمة المحرر **Crystal Quest > Build Whole Project** (نفس الـ Builder المشترك).
- بناء اللاعب: File > Build Settings > Windows (اللعبة FullscreenWindow ‏1920×1080).
- itch.io: ارفع zip بمحتويات `MysteryMansionBuild` + صور من القائمة والغرفة.
- تسليم المشروع: zip بدون `Library, Temp, Logs, UserSettings, *.csproj, *.sln`.

## تحذيرات
- شغّل نسخة لعبة واحدة فقط في كل مرة (لا تفتح CrystalQuest وMysteryMansion معاً حتى لا تتداخل النوافذ).
- أغلق محررات Unity الأخرى قبل إعادة البناء على جهاز ممتلئ الذاكرة.
- موسيقى الخلفية وJingles الفوز/الخسارة أصلية مولّدة لهذا المشروع.
