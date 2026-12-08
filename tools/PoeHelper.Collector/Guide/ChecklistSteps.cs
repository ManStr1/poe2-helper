namespace PoeHelper.Collector.Guide;

internal static class ChecklistSteps
{
    private const int CoverageNeed = 2;

    private static readonly string[] ZoneExamples =
    [
        "верхние ряды тайника или торговца",
        "предмет на земле в верхней части экрана — бросьте предмет, отойдите вниз, наведите на подпись и нажмите F8",
        "надетый предмет в окне экипировки: шлем, оружие",
        "средние ряды тайника",
        "предмет на земле рядом с персонажем (F8)",
        "надетые перчатки, ботинки, пояс или верхние ряды инвентаря",
        "нижние ряды тайника",
        "предмет на земле в нижней части экрана (F8) или флакон на панели флаконов (Ctrl+Alt+C)",
        "нижние ряды инвентаря",
    ];

    private static readonly string[] LargeItemClasses =
    [
        "Body Armours",
        "Staves",
        "Warstaves",
        "Quarterstaves",
        "Bows",
        "Crossbows",
        "Shields",
        "Quivers",
    ];

    public static readonly ChecklistEntry[] Poe1 =
    [
        .. CommonRarities(),
        new("Currency", 6, s => IsCopied(s) && s.Rarity == "Currency",
        [
            "Сфера: Chaos, Divine, Exalted или любая другая",
            "Эссенция",
            "Фоссил",
            "Масло (oil)",
            "Скарабей",
            "Фрагмент или сплинтер",
        ]),
        new("Gem", 4, s => IsCopied(s) && s.Rarity == "Gem",
        [
            "Обычный камень умения",
            "Камень поддержки",
            "Awakened или transfigured камень",
            "Vaal-камень или corrupted камень",
        ]),
        new("Divination card", 2, s => IsCopied(s) && s.Rarity == "Divination Card",
        [
            "Карта гадалки",
            "Другая карта гадалки, лучше со стаком",
        ]),
        new("Иконки влияния в заголовке", 3, s => IsCopied(s) && s.Influences.Length > 0,
        [
            "Предмет с одним влиянием: Shaper, Elder или Conqueror",
            "Предмет с двумя влияниями",
            "Предмет с влиянием Searing Exarch или Eater of Worlds",
        ]),
        .. CommonTail(),
    ];

    public static readonly ChecklistEntry[] Poe2 =
    [
        .. CommonRarities(),
        new("Currency", 6, s => IsCopied(s) && s.Rarity == "Currency" && !IsGem(s),
        [
            "Сфера: Chaos, Exalted, Divine или любая другая",
            "Руна",
            "Soul core",
            "Омен",
            "Эссенция",
            "Distilled emotion или catalyst",
        ]),
        new("Uncut gems", 3, s => IsCopied(s) && IsGem(s),
        [
            "Uncut Skill Gem",
            "Uncut Support Gem",
            "Uncut Spirit Gem",
        ]),
        new("Waystone", 3, s => IsCopied(s) && (s.ItemClass?.Contains("Waystone", StringComparison.OrdinalIgnoreCase) ?? false),
        [
            "Белый waystone",
            "Синий waystone",
            "Жёлтый waystone",
        ]),
        .. CommonTail(),
    ];

    private static IEnumerable<ChecklistEntry> CommonRarities() =>
    [
        new("Normal", 2, s => IsCopied(s) && s.Rarity == "Normal",
        [
            "Белая база оружия",
            "Белая база брони",
        ]),
        new("Magic", 3, s => IsCopied(s) && s.Rarity == "Magic",
        [
            "Синий предмет с префиксом и суффиксом — длинное название",
            "Синий флакон",
            "Любой другой синий предмет",
        ]),
        new("Rare", 3, s => IsCopied(s) && s.Rarity == "Rare" && !s.Unidentified,
        [
            "Опознанная редкая броня",
            "Опознанное редкое оружие",
            "Опознанное редкое кольцо или амулет",
        ]),
        new("Rare unidentified", 2, s => IsCopied(s) && s.Rarity == "Rare" && s.Unidentified,
        [
            "Неопознанный редкий предмет",
            "Ещё один неопознанный редкий, другого класса",
        ]),
        new("Unique", 4, s => IsCopied(s) && s.Rarity == "Unique" && !s.Unidentified,
        [
            "Уник с коротким названием",
            "Уник с длинным названием (3+ слова)",
            "Уник-оружие",
            "Уник-бижутерия или флакон",
        ]),
        new("Unique unidentified", 1, s => IsCopied(s) && s.Rarity == "Unique" && s.Unidentified,
        [
            "Неопознанный уник",
        ]),
    ];

    private static IEnumerable<ChecklistEntry> CommonTail() =>
    [
        new("Край экрана: верх", 1, s => s.IsItem && s.Tag == "edge-top",
            ["Предмет у самого верхнего края экрана — верхний ряд тайника или торговца"], "edge-top"),
        new("Край экрана: низ", 1, s => s.IsItem && s.Tag == "edge-bottom",
            ["Предмет в нижнем ряду инвентаря"], "edge-bottom"),
        new("Край экрана: лево", 1, s => s.IsItem && s.Tag == "edge-left",
            ["Предмет в левой колонке тайника"], "edge-left"),
        new("Край экрана: право", 1, s => s.IsItem && s.Tag == "edge-right",
            ["Предмет в правой колонке инвентаря"], "edge-right"),
        new("Сравнение с надетым", 2, s => s.IsItem && s.Tag == "comparison",
        [
            "Экипировка у торговца или в тайнике, когда рядом виден тултип надетого предмета. Если сравнение не появляется — F10",
            "Ещё одно сравнение, другой слот",
        ], "comparison"),
        new("Фон: инвентарь", 1, s => s.IsItem && s.Tag == "inventory",
            ["Любой предмет в инвентаре"], "inventory"),
        new("Фон: тайник", 1, s => s.IsItem && s.Tag == "stash",
            ["Любой предмет в тайнике"], "stash"),
        new("Фон: торговец", 1, s => s.IsItem && s.Tag == "vendor",
            ["Предмет в окне торговца-NPC"], "vendor"),
        new("Фон: окно трейда", 1, s => s.IsItem && s.Tag == "trade",
            ["Предмет в окне трейда с игроком. Если не с кем — F10"], "trade"),
        new("Крупный предмет", 3, s => s.IsItem && s.Tag == "large-item" && IsLarge(s),
        [
            "Двуручное оружие, посох, лук или нагрудник — курсор в верхней части предмета",
            "Тот же предмет — курсор в нижней части",
            "Другой крупный предмет у края инвентаря или тайника",
        ], "large-item"),
        new("Предмет на земле: светлая локация", 2, s => s.IsItem && s.IsGround && s.Tag == "ground-bright",
        [
            "Бросьте предмет в светлой локации (или найдите лут), наведите курсор на его подпись — появится тултип — и нажмите F8. " +
            "Игра не копирует предметы с земли в буфер, поэтому здесь F8, а не Ctrl+Alt+C",
            "Другой предмет на земле, другой редкости",
        ], "ground-bright", Ground: true),
        new("Предмет на земле: тёмная локация", 2, s => s.IsItem && s.IsGround && s.Tag == "ground-dark",
        [
            "Предмет на земле в тёмной локации — наведите на подпись и нажмите F8",
            "Другой предмет на земле в тёмной локации",
        ], "ground-dark", Ground: true),
        .. Coverage(),
        new("Отрицательные примеры", 5, s => s.Kind == SampleMeta.KindNegative,
        [
            "Курсор на пустой ячейке инвентаря",
            "Курсор на пустой ячейке тайника",
            "Курсор на кнопке или панели интерфейса",
            "Курсор на NPC или другом игроке",
            "Курсор на земле в локации",
        ], Negative: true),
    ];

    // Every item sample counts towards coverage, so some cells fill up during the earlier steps.
    private static IEnumerable<ChecklistEntry> Coverage() =>
        Enumerable.Range(0, 9).Select(zone => new ChecklistEntry(
            $"Покрытие: {ScreenZones.Name(zone)}",
            CoverageNeed,
            s => s.IsItem && ScreenZones.Of(s) == zone,
            [
                $"Курсор в зоне «{ScreenZones.Name(zone)}» (экран делится на 3×3). Например: {ZoneExamples[zone]}",
                $"Ещё один предмет в зоне «{ScreenZones.Name(zone)}», лучше другого типа",
            ],
            Zone: zone));

    private static bool IsCopied(SampleMeta s) => s.IsItem && !s.IsGround;

    private static bool IsGem(SampleMeta s) => s.ItemClass?.Contains("Gem", StringComparison.OrdinalIgnoreCase) ?? false;

    private static bool IsLarge(SampleMeta s) =>
        s.ItemClass is { } itemClass
        && (itemClass.StartsWith("Two Hand", StringComparison.OrdinalIgnoreCase) || LargeItemClasses.Contains(itemClass));
}
