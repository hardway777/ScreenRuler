using System.Collections.Generic;
using System.Linq;

namespace ScreenRuler.State
{
    /// <summary>
    /// Description of a drawing mode: what it is for and how to use it.
    /// </summary>
    public sealed class ModeInfo
    {
        public DrawingMode Mode { get; }

        /// <summary>The key that switches to this mode.</summary>
        public string Key { get; }

        public string Name { get; }

        /// <summary>One line about what the mode is for. Shown when the mode is hovered in the panel.</summary>
        public string Purpose { get; }

        /// <summary>One step per click, in order. The step being waited for is highlighted in the help card.</summary>
        public string[] Steps { get; }

        /// <summary>Keys and mouse actions that matter for this mode.</summary>
        public string[] Notes { get; }

        public ModeInfo(DrawingMode mode, string key, string name, string purpose, string[] steps, string[] notes)
        {
            Mode = mode;
            Key = key;
            Name = name;
            Purpose = purpose;
            Steps = steps;
            Notes = notes;
        }
    }

    /// <summary>
    /// All drawing modes with their texts, in the order they are shown in the mode panel.
    /// </summary>
    public static class ModeCatalog
    {
        public static readonly IReadOnlyList<ModeInfo> Modes = new[]
        {
            new ModeInfo(DrawingMode.Lines, "1", "Линии", "Расстояние между двумя точками",
                new[] { "Поставьте первую точку", "Поставьте вторую точку" },
                new[]
                {
                    "S — прилипание к точкам фигур",
                    "Shift — блокировка оси",
                    "На перспективной плоскости длина поправляется",
                }),

            new ModeInfo(DrawingMode.Angles, "2", "Углы", "Величина угла между двумя линиями",
                new[] { "Поставьте точку на первой стороне угла", "Поставьте вершину угла", "Поставьте точку на второй стороне угла" },
                new[]
                {
                    "После второй точки колесо мыши меняет внутренний угол на внешний и обратно",
                }),

            new ModeInfo(DrawingMode.Circles, "3", "Окружности", "Окружность по центру и радиусу",
                new[] { "Поставьте центр", "Поставьте точку на окружности" },
                new[]
                {
                    "S — прилипание к точкам фигур",
                    "Shift — блокировка оси",
                }),

            new ModeInfo(DrawingMode.Rectangles, "4", "Прямоугольник", "Прямоугольник по двум углам",
                new[] { "Поставьте первый угол", "Поставьте противоположный угол" },
                new[]
                {
                    "S — прилипание к точкам фигур",
                    "Shift — блокировка оси",
                }),

            new ModeInfo(DrawingMode.Grid, "5", "Сетка", "Сетка с заданным размером ячейки",
                new[] { "Поставьте первый угол", "Поставьте противоположный угол" },
                new[]
                {
                    "Колесо мыши — размер ячейки, с Shift — точнее",
                    "S — прилипание к точкам фигур",
                }),

            new ModeInfo(DrawingMode.Markers, "*", "Маркеры", "Отметка точки на изображении",
                new[] { "Поставьте маркер: каждый щелчок добавляет новый" },
                new[]
                {
                    "S — прилипание к точкам фигур",
                }),

            new ModeInfo(DrawingMode.Perspective, "6", "Перспектива", "Размеры на поверхности, снятой под углом",
                new[]
                {
                    "Поставьте левый конец основания",
                    "Поставьте правый конец основания и введите его реальную ширину",
                    "Поставьте точку над левым концом и введите реальную высоту",
                    "Поставьте точку над правым концом",
                },
                new[]
                {
                    "После четвёртой точки режим сам меняется на «Линии»",
                    "Точки 3 и 4 ставятся над точками 1 и 2. Если идти по кругу, плоскость сложится «бабочкой»",
                }),

            new ModeInfo(DrawingMode.Recalibrate, "R", "Калибровка", "Масштаб по линии известной длины",
                new[] { "Нажмите на нарисованную линию", "Введите её реальную длину" },
                new[]
                {
                    "Масштаб изменится для всей картинки",
                }),
        };

        /// <summary>General controls, shown by the Help item of the context menu.</summary>
        public static readonly string[] GeneralHelp = new[]
        {
            "Левая кнопка мыши — поставить точку. Если потянуть — сдвинется окно",
            "Средняя кнопка — отменить рисование. Если ничего не рисуется — очистить всё",
            "Колесо — настроить значение текущего режима",
            "Shift + колесо — прозрачность фона",
            "S — прилипание к точкам фигур, D — направляющие",
            "Shift — блокировка оси",
            "Ctrl — блокировка курсора для точной установки",
            "Стрелки — панорамирование, Home — вернуть как было",
            "C — захватить фон, X — очистить фон",
            "? или H — справка по текущему режиму",
        };

        public static ModeInfo Get(DrawingMode mode) => Modes.First(m => m.Mode == mode);
    }
}
