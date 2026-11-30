using System.Collections.Generic;
using ShadowTan.Narrative;
using UnityEditor;
using UnityEngine;

namespace ShadowTan.EditorTools.Narrative
{
    // Заполняет Slideshow_*.asset по сценарию озвучки (VoiceText_updated.html) и картинкам из Chinaframes.
    // Код реплики X-Y-Z: X — номер реплики в кадре сценария, Y — номер кадра в слайд-шоу, Z — номер слайд-шоу.
    // Слайд = картинка + реплики. Кадр сценария может занимать два слайда (пролог: кадр 10), а кадр без реплик
    // может быть пропущен, если на него нет картинки (финал: кадр 27). Реплики и озвучка не теряются.
    // Дорожка: Audio/Narrative/Voice/<Персонаж>/X-Y-Z.mp3. Картинка: Art/Slides/<Папка>/<файл>; нет — заглушка.
    // Запуск перезаписывает слайды целиком (nextScene и outroMessages не трогает).
    public static class SlideshowVoiceScript
    {
        private const string DataDir = "Assets/_Project/Data/Narrative/Slideshows";
        private const string VoiceDir = "Assets/_Project/Audio/Narrative/Voice";
        private const string ArtDir = "Assets/_Project/Art/Slides";
        private const string PlaceholderDir = "Assets/_Project/Art/Slides/_Placeholder";
        private const int PlaceholderCount = 3;
        private const int MaxTextureSize = 2048;

        private const string Girl = "Heroine";
        private const string Hundun = "Hundun";

        private sealed class L
        {
            public string Code, Speaker, Ru, Zh;
            public L(string code, string speaker, string ru, string zh) { Code = code; Speaker = speaker; Ru = ru; Zh = zh; }
        }

        // Слайд: кадр сценария (Y), файл картинки, реплики.
        private sealed class S
        {
            public int Frame;
            public string Image;
            public L[] Lines;
            public S(int frame, string image, params L[] lines) { Frame = frame; Image = image; Lines = lines; }
        }

        private sealed class Show
        {
            public string Id, ArtFolder;
            public int FrameCount; // сколько кадров в сценарии этого слайд-шоу
            public S[] Slides;
        }

        private static readonly Show[] Shows =
        {
            // Слайд-шоу 1 — Пролог «Тюрьма Хуньдуня», кадры 1–13, 14 картинок (кадр 10 — две картинки).
            new Show { Id = "qinglong", ArtFolder = "Qinglong", FrameCount = 13, Slides = new[]
            {
                new S(1, "S_qinglong_01.jpg"), // Обычный день на МКС
                new S(2, "S_qinglong_02.jpg"), // Солнечная вспышка
                new S(3, "S_qinglong_03.jpg", new L("1-3-1", Girl, "А-а-а!", "啊——！")), // Катастрофа
                new S(4, "S_qinglong_04.jpg"), // Потеря сознания
                new S(5, "S_qinglong_05.jpg", new L("1-5-1", Girl, "Что?..", "什么……？")), // Пробуждение
                new S(6, "S_qinglong_06.png", new L("1-6-1", Girl, "Эй, ребята!", "喂，伙计们！")), // Поиск экипажа
                new S(7, "S_qinglong_07.png", // Звёздное небо
                    new L("1-7-1", Girl, "Где мы находимся?", "我们在哪儿？"),
                    new L("2-7-1", Hundun, "Очень далеко отсюда.", "离原来的地方很远。")),
                new S(8, "S_qinglong_08.jpg", // Первая встреча
                    new L("1-8-1", Girl, "А-а-а! Ты кто?!", "啊——！你是谁？！"),
                    new L("2-8-1", Hundun, "Успокойся. Я не причиню тебе вреда. Моё имя — Хуньдунь. Я заточён здесь уже очень давно.", "冷静点。我不会伤害你。我叫混沌，已经被囚禁在这里很久了。"),
                    new L("3-8-1", Girl, "Как это ты здесь давно? Мы же находимся на МКС…", "你怎么会在这里待了这么久？我们明明在国际空间站上啊……"),
                    new L("4-8-1", Hundun, "Сейчас мы находимся на краю нашего мира. Это тюрьма. И время от времени она затягивает различные предметы из космоса. Похоже, на этот раз ей удалось затянуть твою станцию.", "我们现在位于这个世界的尽头。这里是一座监狱。它时不时会把宇宙中的各种物体吸进来。看来这一次，它把你的空间站也吸进来了。"),
                    new L("5-8-1", Girl, "А где все остальные?", "那其他人呢？"),
                    new L("6-8-1", Hundun, "Тюрьма растворила их. Они не смогли сохраниться. Но почему-то ты смогла. Ты особенная. Значит, у тебя ещё есть шанс вернуться домой.", "这座监狱让他们消散了。他们没能保住自己的形体。但不知为何，你却做到了。你很特别。这意味着你还有机会回家。")),
                new S(9, "S_qinglong_09.png", // Возможность вернуться домой
                    new L("1-9-1", Girl, "И что теперь делать?", "那现在该怎么办？"),
                    new L("2-9-1", Hundun, "Сейчас коридоры твоей станции прячут в себе четыре мира. В каждом из них обитает могущественный страж. Одолей их всех, и сможешь вернуться домой.", "现在，你的空间站的通道中隐藏着四个世界。每个世界都有一位强大的守护者。击败他们，你就能回家。"),
                    new L("3-9-1", Girl, "Что?! Да почему я должна тебе верить?!", "什么？！我凭什么相信你？！"),
                    new L("4-9-1", Hundun, "Здесь больше некому верить. А со стражами тебе вряд ли удастся договориться.", "这里已经没有其他人可以相信了。至于那些守护者，恐怕你也没办法和他们谈妥。")),
                new S(10, "S_qinglong_10.jpg", // Извлечение звезды: тянется к звезде
                    new L("1-10-1", Hundun, "Видишь эту звезду? Вытащи её.", "看到这颗星星了吗？把它拔出来。"),
                    new L("2-10-1", Girl, "Зачем?", "为什么？")),
                new S(10, "S_qinglong_11.jpg", // Извлечение звезды: звезда в руке
                    new L("3-10-1", Hundun, "Она укажет тебе дорогу и поможет найти слабые места этих существ.", "它会为你指引方向，并帮助你找到那些生灵的弱点。")),
                new S(11, "S_qinglong_12.jpg", new L("1-11-1", Hundun, "И захвати этот молоток. Вряд ли здесь найдётся что-то более подходящее для сражения.", "再带上那把锤子吧。这里恐怕找不到更适合战斗的东西了。")), // Молоток
                new S(12, "S_qinglong_13.jpg", new L("1-12-1", Hundun, "Первый страж — лазурный дракон весны. Незаметно подберись к его жемчужине и разбей её.", "第一位守护者是春之青龙。悄悄接近他的宝珠，把它打碎。")), // Отправление к Цинлуну
                new S(13, "S_qinglong_14.jpg", new L("1-13-1", Hundun, "Сделай всё, как я сказал, — и ты снова увидишь Землю.", "按照我说的去做，你就能再次见到地球。")), // Испуг
            }},

            // Слайд-шоу 2 — переход от весны к лету, кадры 14–17.
            new Show { Id = "zhuque", ArtFolder = "Zhuque", FrameCount = 4, Slides = new[]
            {
                new S(1, "S_zhuque_01.jpg"), // Возвращение
                new S(2, "S_zhuque_02.png", // Разговор после весны
                    new L("1-2-2", Girl, "Часть звёзд исчезла. Это из-за того дракона?", "有一部分星星消失了。是因为那条龙吗？"),
                    new L("2-2-2", Hundun, "Да. Эта тюрьма постепенно теряет свою силу. Значит, ты всё делаешь правильно.", "是的。这座监狱正在逐渐失去力量。说明你做得没错。"),
                    new L("3-2-2", Hundun, "Следующее существо — огромная птица. Её хвост очень чувствителен. Попробуй подобраться к нему. И остерегайся лавы.", "下一个生灵是一只巨鸟。它的尾巴非常敏感。试着接近它的尾巴，但要小心熔岩。")),
                new S(3, "S_zhuque_03.jpg"), // Отправление к Чжуцюэ
                new S(4, "S_zhuque_04.jpg", new L("1-4-2", Hundun, "Поторопись.", "抓紧时间。")), // Уверенность
            }},

            // Слайд-шоу 3 — переход от лета к осени, кадры 18–21.
            new Show { Id = "baihu", ArtFolder = "Baihu", FrameCount = 4, Slides = new[]
            {
                new S(1, "S_baihu_01.jpg"), // Возвращение
                new S(2, "S_baihu_02.png", new L("1-2-3", Hundun, "Ты справилась с птицей. Видишь, ещё немного, и ты выберешься отсюда. Следующий страж — белый тигр осени. Он страшен на вид, но у него есть одна слабость. Он ужасно боится металла. Помаши молотком прямо перед его мордой, и он тут же отступит, спрячется среди деревьев. А ещё тигр плохо видит, особенно когда бросается в прыжке. Разогнавшись, он уже не замечает, что оказалось перед ним.", "你打败了那只鸟。你看，再坚持一下，你就能离开这里了。下一位守护者是秋之白虎。他看起来很可怕，但有一个弱点：他非常害怕金属。在他面前挥动锤子，他就会立刻退缩，躲进树林里。而且白虎的视力不好，尤其是在扑跃的时候。一旦冲起来，他就注意不到前方有什么了。")), // Разговор после лета
                new S(3, "S_baihu_03.jpg"), // Отправление к Байху
                new S(4, "S_baihu_04.jpg", new L("1-4-3", Girl, "Да хорошо, хорошо, иду я.", "好啦，好啦，我这就去。")), // Решительность
            }},

            // Слайд-шоу 4 — переход от осени к зиме, кадры 22–25.
            new Show { Id = "xuanwu", ArtFolder = "Xuanwu", FrameCount = 4, Slides = new[]
            {
                new S(1, "S_xuanwu_01.jpg", new L("1-1-4", Girl, "Эх…", "唉……")), // Возвращение
                new S(2, "S_xuanwu_02.jpg", // Разговор после осени
                    new L("1-2-4", Girl, "А кто вообще создал это место? Почему тебя здесь заточили?", "这里究竟是谁创造的？你为什么会被囚禁在这里？"),
                    new L("2-2-4", Hundun, "Когда Паньгу создал этот мир, он отделил порядок от хаоса. Для хаоса в его мире не нашлось места. Так я оказался здесь, на самом краю Вселенной.", "盘古创造这个世界时，将秩序与混沌分离。他的世界容不下混沌，于是我被囚禁在这里，宇宙的尽头。"),
                    new L("3-2-4", Girl, "И осталось победить только одного?", "所以，只剩下最后一个了？"),
                    new L("4-2-4", Hundun, "Да, огромная черепаха и змея. Дождись, когда змея подставит свой хвост. После того как победишь змею, используй её хребты, чтобы добраться до сердца черепахи. И всё закончится.", "是的，一只巨龟和一条蛇。等蛇露出尾巴。打败蛇之后，沿着它背上的脊状突起前进，到达巨龟的心脏。一切就会结束。")),
                new S(3, "S_xuanwu_03.jpg"), // Отправление к Сюаньу
                new S(4, "S_xuanwu_04.jpg", new L("1-4-4", Girl, "Ещё немного…", "再坚持一下……")), // Последнее испытание
            }},

            // Слайд-шоу 5 — финал «Освобождение Хуньдуня», кадры 26–30, 4 картинки.
            // Кадр 27 (подход к иллюминатору, без реплик) слит с кадром 28: на картинке уже пустой иллюминатор.
            new Show { Id = "finale", ArtFolder = "Finale", FrameCount = 5, Slides = new[]
            {
                new S(1, "S_finale_01.jpg", new L("1-1-5", Girl, "Фух, я справилась.", "呼，我做到了。")), // Последнее возвращение
                new S(3, "S_finale_02.png", new L("1-3-5", Girl, "Хуньдунь?..", "混沌……？")), // Пустой космос
                new S(4, "S_finale_03.png"), // Появление Хуньдуня
                new S(5, "S_finale_04.jpg"), // Нападение
            }},
        };

        [MenuItem("ShadowTan/Narrative/Fill Slideshows From Voice Script")]
        public static void Fill()
        {
            var missingVoice = new List<string>();
            var missingArt = new List<string>();

            for (int z = 0; z < Shows.Length; z++)
            {
                var show = Shows[z];
                string path = $"{DataDir}/Slideshow_{show.Id}.asset";
                var data = AssetDatabase.LoadAssetAtPath<SlideshowData>(path);
                if (data == null)
                {
                    Debug.LogError($"[VoiceScript] Нет ассета {path}. Сначала ShadowTan/Narrative/Build Slideshow Scenes.");
                    continue;
                }

                Undo.RecordObject(data, "Fill Slideshows From Voice Script");
                data.slides.Clear();
                var linesInFrame = new Dictionary<int, int>();
                int lastFrame = 0;
                for (int i = 0; i < show.Slides.Length; i++)
                {
                    var def = show.Slides[i];
                    if (def.Frame < lastFrame || def.Frame > show.FrameCount)
                        Debug.LogError($"[VoiceScript] {show.Id}: слайд {i + 1} ссылается на кадр {def.Frame} не по порядку.");
                    lastFrame = def.Frame;

                    var slide = new Slide { image = SlideImage(show, def.Image, i, missingArt) };
                    foreach (var l in def.Lines)
                    {
                        linesInFrame.TryGetValue(def.Frame, out int x);
                        linesInFrame[def.Frame] = ++x;
                        string expected = $"{x}-{def.Frame}-{z + 1}";
                        if (l.Code != expected)
                            Debug.LogError($"[VoiceScript] Код {l.Code} стоит на месте {expected}. Проверь сценарий.");

                        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{VoiceDir}/{l.Speaker}/{l.Code}.mp3");
                        if (clip == null) missingVoice.Add($"{l.Code} ({l.Speaker})");
                        slide.lines.Add(new SlideLine { voiceOver = clip, captionRu = l.Ru, captionZh = l.Zh });
                    }
                    data.slides.Add(slide);
                }
                EditorUtility.SetDirty(data);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[VoiceScript] Слайд-шоу заполнены по сценарию.");
            if (missingVoice.Count > 0) Debug.LogWarning("[VoiceScript] Нет дорожек: " + string.Join(", ", missingVoice));
            if (missingArt.Count > 0) Debug.LogWarning("[VoiceScript] Слайды на заглушках: " + string.Join(", ", missingArt));
        }

        private static Sprite SlideImage(Show show, string file, int slideIndex, List<string> missingArt)
        {
            string artPath = $"{ArtDir}/{show.ArtFolder}/{file}";
            if (AssetDatabase.LoadMainAssetAtPath(artPath) != null)
            {
                EnsureSprite(artPath);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(artPath);
                if (sprite != null) return sprite;
            }
            missingArt.Add(artPath);
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{PlaceholderDir}/S_{show.Id}_{slideIndex % PlaceholderCount:00}.png");
        }

        // Картинки слайдов — UI-спрайты без мип-карт, с качественным сжатием (рисованные кадры, градиенты).
        private static void EnsureSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single
                && !importer.mipmapEnabled && importer.maxTextureSize == MaxTextureSize
                && importer.textureCompression == TextureImporterCompression.CompressedHQ) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = MaxTextureSize;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }
    }
}
