using System.Collections.Generic;
using ShadowTan.Narrative;
using UnityEditor;
using UnityEngine;

namespace ShadowTan.EditorTools.Narrative
{
    // Заполняет Slideshow_*.asset по сценарию озвучки (VoiceText_updated.html): кадры, реплики, дорожки.
    // Код реплики X-Y-Z: X — номер реплики в кадре, Y — номер кадра в слайд-шоу, Z — номер слайд-шоу.
    // Дорожка ищется по коду: Audio/Narrative/Voice/<Персонаж>/X-Y-Z.mp3.
    // Картинка кадра: Art/Slides/<Id>/S_<id>_<YY>.png; нет — заглушка из Art/Slides/_Placeholder.
    // Запуск перезаписывает слайды целиком (nextScene и outroMessages не трогает).
    public static class SlideshowVoiceScript
    {
        private const string DataDir = "Assets/_Project/Data/Narrative/Slideshows";
        private const string VoiceDir = "Assets/_Project/Audio/Narrative/Voice";
        private const string ArtDir = "Assets/_Project/Art/Slides";
        private const string PlaceholderDir = "Assets/_Project/Art/Slides/_Placeholder";
        private const int PlaceholderCount = 3;

        private const string Girl = "Heroine";
        private const string Hundun = "Hundun";

        private sealed class L
        {
            public string Code, Speaker, Ru, Zh;
            public L(string code, string speaker, string ru, string zh) { Code = code; Speaker = speaker; Ru = ru; Zh = zh; }
        }

        private sealed class Show
        {
            public string Id, ArtFolder;
            public L[][] Frames; // индекс — номер кадра внутри слайд-шоу минус 1
        }

        private static readonly L[] None = new L[0];

        private static readonly Show[] Shows =
        {
            // Слайд-шоу 1 — Пролог «Тюрьма Хуньдуня», кадры 1–13.
            new Show { Id = "qinglong", ArtFolder = "Qinglong", Frames = new[]
            {
                None, // 01 Обычный день на МКС
                None, // 02 Солнечная вспышка
                new[] { new L("1-3-1", Girl, "А-а-а!", "啊——！") }, // 03 Катастрофа
                None, // 04 Потеря сознания
                new[] { new L("1-5-1", Girl, "Что?..", "什么……？") }, // 05 Пробуждение
                new[] { new L("1-6-1", Girl, "Эй, ребята!", "喂，伙计们！") }, // 06 Поиск экипажа
                new[] // 07 Звёздное небо
                {
                    new L("1-7-1", Girl, "Где мы находимся?", "我们在哪儿？"),
                    new L("2-7-1", Hundun, "Очень далеко отсюда.", "离原来的地方很远。"),
                },
                new[] // 08 Первая встреча
                {
                    new L("1-8-1", Girl, "А-а-а! Ты кто?!", "啊——！你是谁？！"),
                    new L("2-8-1", Hundun, "Успокойся. Я не причиню тебе вреда. Моё имя — Хуньдунь. Я заточён здесь уже очень давно.", "冷静点。我不会伤害你。我叫混沌，已经被囚禁在这里很久了。"),
                    new L("3-8-1", Girl, "Как это ты здесь давно? Мы же находимся на МКС…", "你怎么会在这里待了这么久？我们明明在国际空间站上啊……"),
                    new L("4-8-1", Hundun, "Сейчас мы находимся на краю нашего мира. Это тюрьма. И время от времени она затягивает различные предметы из космоса. Похоже, на этот раз ей удалось затянуть твою станцию.", "我们现在位于这个世界的尽头。这里是一座监狱。它时不时会把宇宙中的各种物体吸进来。看来这一次，它把你的空间站也吸进来了。"),
                    new L("5-8-1", Girl, "А где все остальные?", "那其他人呢？"),
                    new L("6-8-1", Hundun, "Тюрьма растворила их. Они не смогли сохраниться. Но почему-то ты смогла. Ты особенная. Значит, у тебя ещё есть шанс вернуться домой.", "这座监狱让他们消散了。他们没能保住自己的形体。但不知为何，你却做到了。你很特别。这意味着你还有机会回家。"),
                },
                new[] // 09 Возможность вернуться домой
                {
                    new L("1-9-1", Girl, "И что теперь делать?", "那现在该怎么办？"),
                    new L("2-9-1", Hundun, "Сейчас коридоры твоей станции прячут в себе четыре мира. В каждом из них обитает могущественный страж. Одолей их всех, и сможешь вернуться домой.", "现在，你的空间站的通道中隐藏着四个世界。每个世界都有一位强大的守护者。击败他们，你就能回家。"),
                    new L("3-9-1", Girl, "Что?! Да почему я должна тебе верить?!", "什么？！我凭什么相信你？！"),
                    new L("4-9-1", Hundun, "Здесь больше некому верить. А со стражами тебе вряд ли удастся договориться.", "这里已经没有其他人可以相信了。至于那些守护者，恐怕你也没办法和他们谈妥。"),
                },
                new[] // 10 Извлечение звезды
                {
                    new L("1-10-1", Hundun, "Видишь эту звезду? Вытащи её.", "看到这颗星星了吗？把它拔出来。"),
                    new L("2-10-1", Girl, "Зачем?", "为什么？"),
                    new L("3-10-1", Hundun, "Она укажет тебе дорогу и поможет найти слабые места этих существ.", "它会为你指引方向，并帮助你找到那些生灵的弱点。"),
                },
                new[] { new L("1-11-1", Hundun, "И захвати этот молоток. Вряд ли здесь найдётся что-то более подходящее для сражения.", "再带上那把锤子吧。这里恐怕找不到更适合战斗的东西了。") }, // 11 Молоток
                new[] { new L("1-12-1", Hundun, "Первый страж — лазурный дракон весны. Незаметно подберись к его жемчужине и разбей её.", "第一位守护者是春之青龙。悄悄接近他的宝珠，把它打碎。") }, // 12 Отправление к Цинлуну
                new[] { new L("1-13-1", Hundun, "Сделай всё, как я сказал, — и ты снова увидишь Землю.", "按照我说的去做，你就能再次见到地球。") }, // 13 Испуг
            }},

            // Слайд-шоу 2 — переход от весны к лету, кадры 14–17.
            new Show { Id = "zhuque", ArtFolder = "Zhuque", Frames = new[]
            {
                None, // 14 Возвращение
                new[] // 15 Разговор после весны
                {
                    new L("1-2-2", Girl, "Часть звёзд исчезла. Это из-за того дракона?", "有一部分星星消失了。是因为那条龙吗？"),
                    new L("2-2-2", Hundun, "Да. Эта тюрьма постепенно теряет свою силу. Значит, ты всё делаешь правильно.", "是的。这座监狱正在逐渐失去力量。说明你做得没错。"),
                    new L("3-2-2", Hundun, "Следующее существо — огромная птица. Её хвост очень чувствителен. Попробуй подобраться к нему. И остерегайся лавы.", "下一个生灵是一只巨鸟。它的尾巴非常敏感。试着接近它的尾巴，但要小心熔岩。"),
                },
                None, // 16 Отправление к Чжуцюэ
                new[] { new L("1-4-2", Hundun, "Поторопись.", "抓紧时间。") }, // 17 Уверенность
            }},

            // Слайд-шоу 3 — переход от лета к осени, кадры 18–21.
            new Show { Id = "baihu", ArtFolder = "Baihu", Frames = new[]
            {
                None, // 18 Возвращение (повтор кадра 14)
                new[] { new L("1-2-3", Hundun, "Ты справилась с птицей. Видишь, ещё немного, и ты выберешься отсюда. Следующий страж — белый тигр осени. Он страшен на вид, но у него есть одна слабость. Он ужасно боится металла. Помаши молотком прямо перед его мордой, и он тут же отступит, спрячется среди деревьев. А ещё тигр плохо видит, особенно когда бросается в прыжке. Разогнавшись, он уже не замечает, что оказалось перед ним.", "你打败了那只鸟。你看，再坚持一下，你就能离开这里了。下一位守护者是秋之白虎。他看起来很可怕，但有一个弱点：他非常害怕金属。在他面前挥动锤子，他就会立刻退缩，躲进树林里。而且白虎的视力不好，尤其是在扑跃的时候。一旦冲起来，他就注意不到前方有什么了。") }, // 19 Разговор после лета
                None, // 20 Отправление к Байху (повтор кадра 12)
                new[] { new L("1-4-3", Girl, "Да хорошо, хорошо, иду я.", "好啦，好啦，我这就去。") }, // 21 Решительность
            }},

            // Слайд-шоу 4 — переход от осени к зиме, кадры 22–25.
            new Show { Id = "xuanwu", ArtFolder = "Xuanwu", Frames = new[]
            {
                new[] { new L("1-1-4", Girl, "Эх…", "唉……") }, // 22 Возвращение
                new[] // 23 Разговор после осени
                {
                    new L("1-2-4", Girl, "А кто вообще создал это место? Почему тебя здесь заточили?", "这里究竟是谁创造的？你为什么会被囚禁在这里？"),
                    new L("2-2-4", Hundun, "Когда Паньгу создал этот мир, он отделил порядок от хаоса. Для хаоса в его мире не нашлось места. Так я оказался здесь, на самом краю Вселенной.", "盘古创造这个世界时，将秩序与混沌分离。他的世界容不下混沌，于是我被囚禁在这里，宇宙的尽头。"),
                    new L("3-2-4", Girl, "И осталось победить только одного?", "所以，只剩下最后一个了？"),
                    new L("4-2-4", Hundun, "Да, огромная черепаха и змея. Дождись, когда змея подставит свой хвост. После того как победишь змею, используй её хребты, чтобы добраться до сердца черепахи. И всё закончится.", "是的，一只巨龟和一条蛇。等蛇露出尾巴。打败蛇之后，沿着它背上的脊状突起前进，到达巨龟的心脏。一切就会结束。"),
                },
                None, // 24 Отправление к Сюаньу (повтор кадра 12)
                new[] { new L("1-4-4", Girl, "Ещё немного…", "再坚持一下……") }, // 25 Последнее испытание
            }},

            // Слайд-шоу 5 — финал «Освобождение Хуньдуня», кадры 26–30.
            new Show { Id = "finale", ArtFolder = "Finale", Frames = new[]
            {
                new[] { new L("1-1-5", Girl, "Фух, я справилась.", "呼，我做到了。") }, // 26 Последнее возвращение
                None, // 27 Приближение к иллюминатору
                new[] { new L("1-3-5", Girl, "Хуньдунь?..", "混沌……？") }, // 28 Пустой космос
                None, // 29 Появление Хуньдуня
                None, // 30 Нападение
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
                for (int y = 0; y < show.Frames.Length; y++)
                {
                    var slide = new Slide { image = FrameImage(show, y + 1, missingArt) };
                    var frameLines = show.Frames[y];
                    for (int x = 0; x < frameLines.Length; x++)
                    {
                        var l = frameLines[x];
                        string expected = $"{x + 1}-{y + 1}-{z + 1}";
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
            if (missingArt.Count > 0) Debug.Log("[VoiceScript] Кадры на заглушках: " + string.Join(", ", missingArt));
        }

        private static Sprite FrameImage(Show show, int frame, List<string> missingArt)
        {
            string artPath = $"{ArtDir}/{show.ArtFolder}/S_{show.Id}_{frame:00}.png";
            if (AssetDatabase.LoadMainAssetAtPath(artPath) != null)
            {
                EnsureSprite(artPath);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(artPath);
                if (sprite != null) return sprite;
            }
            missingArt.Add($"{show.Id} {frame:00}");
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{PlaceholderDir}/S_{show.Id}_{(frame - 1) % PlaceholderCount:00}.png");
        }

        private static void EnsureSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
    }
}
