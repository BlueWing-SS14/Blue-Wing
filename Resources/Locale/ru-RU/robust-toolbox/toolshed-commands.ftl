command-help-usage =
    Использование:
command-help-invertible =
    Префикс not инвертирует действие команды.
command-description-tpto =
    Перемещает переданные сущности к указанной цели.
command-description-player-list =
    Возвращает все игровые сессии.
command-description-player-self =
    Возвращает текущую игровую сессию.
command-description-player-imm =
    Возвращает сессию указанного игрока.
command-description-player-entity =
    Возвращает сущности, которыми управляют игроки из переданных сессий.
command-description-self =
    Возвращает сущность, привязанную к текущей сессии.
command-description-physics-velocity =
    Возвращает линейную скорость переданных сущностей.
command-description-physics-angular-velocity =
    Возвращает угловую скорость переданных сущностей.
command-description-buildinfo =
    Показывает сведения о сборке игры.
command-description-cmd-list =
    Выводит команды, доступные на текущей стороне.
command-description-explain =
    Показывает описания и сигнатуры команд в указанном выражении. Работает только с выражениями, которые можно разобрать.
command-description-search =
    Ищет заданное значение во входных данных.
command-description-stopwatch =
    Измеряет время выполнения указанного выражения.
command-description-types-consumers =
    Выводит команды, которые принимают указанный тип.
command-description-types-tree =
    Для отладки. Выводит все типы, к которым интерпретатор может привести входное значение.
command-description-types-gettype =
    Возвращает тип входного значения.
command-description-types-fullname =
    Возвращает полное имя входного типа в CoreCLR.
command-description-as =
    Приводит входное значение к указанному типу. Помогает явно указать тип, если интерпретатор не может вывести его сам.
command-description-count =
    Подсчитывает элементы на входе и возвращает целое число.
command-description-map =
    Применяет указанный блок к каждому входному элементу.
command-description-select =
    Выбирает N элементов или N% элементов. С префиксом not выбирает все элементы, кроме указанного количества или доли.
command-description-comp =
    Возвращает заданный компонент переданных сущностей. Сущности без этого компонента пропускаются.
command-description-delete =
    Удаляет переданные сущности.
command-description-ent =
    Возвращает сущность по указанному идентификатору.
command-description-entities =
    Возвращает все сущности на сервере.
command-description-paused =
    Фильтрует переданные сущности по состоянию паузы.
command-description-with =
    Фильтрует переданные сущности по наличию указанного компонента.
command-description-fuck =
    Выбрасывает исключение.
command-description-ecscomp-listty =
    Перечисляет все зарегистрированные типы компонентов.
command-description-cd =
    Меняет текущий каталог сессии по относительному или абсолютному пути.
command-description-ls-here =
    Показывает содержимое текущего каталога.
command-description-ls-in =
    Показывает содержимое каталога по относительному или абсолютному пути.
command-description-methods-get =
    Возвращает все методы входного типа.
command-description-methods-overrides =
    Возвращает методы, переопределённые во входном типе.
command-description-methods-overridesfrom =
    Возвращает методы указанного базового типа, переопределённые во входном типе.
command-description-cmd-moo =
    Задаёт важные вопросы.
command-description-cmd-descloc =
    Возвращает строку локализации описания команды.
command-description-cmd-getshim =
    Возвращает обёртку для выполнения команды.
command-description-help =
    Показывает краткую справку по Toolshed.
command-description-ioc-registered =
    Возвращает типы, зарегистрированные в IoCManager текущего потока. Обычно это игровой поток.
command-description-ioc-get =
    Возвращает экземпляр зарегистрированного в IoC типа.
command-description-loc-tryloc =
    Возвращает строку локализации или null, если строка отсутствует.
command-description-loc-loc =
    Возвращает строку локализации. Если она отсутствует, возвращает исходную строку.
command-description-physics-angular_velocity =
    Возвращает угловую скорость указанных сущностей.
command-description-vars =
    Перечисляет все переменные текущей сессии.
command-description-any =
    Возвращает true, если на входе есть хотя бы одно значение, и false в остальных случаях.
command-description-contains =
    Проверяет, есть ли указанное значение во входной последовательности.
command-description-ArrowCommand =
    Присваивает входное значение переменной.
command-description-isempty =
    Возвращает true, если входная последовательность пуста, и false в остальных случаях.
command-description-isnull =
    Возвращает true, если входное значение равно null, и false в остальных случаях.
command-description-unique =
    Удаляет повторяющиеся значения из входной последовательности.
command-description-where =
    Фильтрует последовательность IEnumerable<T> блоком T -> bool. Блок определяет, оставить ли каждый элемент.
command-description-do =
    Для совместимости с BQL. Применяет указанные старые команды к входной последовательности.
command-description-named =
    Фильтрует сущности по имени с помощью регулярного выражения ^selector$.
command-description-prototyped =
    Фильтрует сущности по их прототипу.
command-description-nearby =
    Собирает сущности в указанном радиусе от входных сущностей.
command-description-first =
    Возвращает первый элемент переданной последовательности.
command-description-splat =
    Создаёт список из N копий переданного блока, значения или переменной.
command-description-val =
    Приводит значение, блок или переменную к указанному типу. Помогает обойти ограничения работы с переменными.
command-description-var =
    Возвращает содержимое переменной и пытается определить её тип. В составной команде, которая изменяет переменную, может понадобиться val.
command-description-actor-controlled =
    Фильтрует сущности по наличию активного управления.
command-description-actor-session =
    Возвращает сессии, связанные с переданными сущностями.
command-description-physics-parent =
    Возвращает родительские сущности для переданных.
command-description-emplace =
    Выполняет блок для каждого входного значения, передавая его через $value. Для сущностей также доступны $wx, $wy, $proto, $desc, $name и $paused. Дополнительные переменные для других типов описаны в их документации.
command-description-AddCommand =
    Складывает числа.
command-description-SubtractCommand =
    Вычитает числа.
command-description-MultiplyCommand =
    Умножает числа.
command-description-DivideCommand =
    Делит числа.
command-description-min =
    Возвращает меньшее из двух значений.
command-description-max =
    Возвращает большее из двух значений.
command-description-BitAndCommand =
    Выполняет побитовое И.
command-description-bitor =
    Выполняет побитовое ИЛИ.
command-description-BitXorCommand =
    Выполняет побитовое исключающее ИЛИ.
command-description-neg =
    Меняет знак входного значения.
command-description-GreaterThanCommand =
    Проверяет условие x > y.
command-description-LessThanCommand =
    Проверяет условие x < y.
command-description-GreaterThanOrEqualCommand =
    Проверяет условие x >= y.
command-description-LessThanOrEqualCommand =
    Проверяет условие x <= y.
command-description-EqualCommand =
    Возвращает true, если входные значения равны.
command-description-NotEqualCommand =
    Возвращает true, если входные значения различаются.
command-description-append =
    Добавляет значение в конец входной последовательности.
command-description-DefaultIfNullCommand =
    Заменяет null значением по умолчанию для типа. Поддерживаются только значимые типы.
command-description-OrValueCommand =
    Если входное значение равно null, использует указанный запасной вариант.
command-description-DebugPrintCommand =
    Печатает значение для отладки и передаёт его дальше.
command-description-i =
    Целочисленная константа.
command-description-f =
    Константа типа float.
command-description-s =
    Строковая константа.
command-description-b =
    Логическая константа.
command-description-join =
    Объединяет две последовательности в одну.
command-description-reduce =
    Сворачивает последовательность в одно значение указанным блоком. Левый операнд подразумевается, правый доступен в $value.
command-description-rep =
    Повторяет входное значение N раз и возвращает последовательность.
command-description-take =
    Берёт N значений из входной последовательности.
command-description-spawn-at =
    Создаёт сущность по указанным координатам.
command-description-spawn-on =
    Создаёт сущность в координатах указанной сущности.
command-description-spawn-in =
    Создаёт сущность внутри указанного контейнера. Если она туда не помещается, создаёт её на месте контейнера.
command-description-spawn-attached =
    Создаёт сущность с указанной родительской сущностью в локальной точке (0, 0).
command-description-mappos =
    Возвращает координаты сущности на её текущей карте.
command-description-pos =
    Возвращает координаты сущности.
command-description-tp-coords =
    Перемещает переданные сущности к заданным координатам.
command-description-tp-to =
    Перемещает переданные сущности к указанной сущности.
command-description-tp-into =
    Перемещает переданные сущности в локальную точку (0, 0) указанной родительской сущности.
command-description-comp-get =
    Получает указанный компонент сущности.
command-description-comp-add =
    Добавляет указанный компонент к сущности.
command-description-comp-ensure =
    Добавляет указанный компонент к сущности, если его ещё нет.
command-description-comp-has =
    Проверяет наличие указанного компонента у сущности.
command-description-AddVecCommand =
    Прибавляет одно и то же число к каждому входному элементу.
command-description-SubVecCommand =
    Вычитает одно и то же число из каждого входного элемента.
command-description-MulVecCommand =
    Умножает каждый входной элемент на одно и то же число.
command-description-DivVecCommand =
    Делит каждый входной элемент на одно и то же число.
command-description-rng-to =
    Возвращает случайное число от входного значения включительно до аргумента исключительно.
command-description-rng-from =
    Возвращает случайное число от аргумента включительно до входного значения исключительно.
command-description-rng-prob =
    Возвращает true с указанной вероятностью от 0 до 1, а в остальных случаях возвращает false.
command-description-sum =
    Вычисляет сумму входных значений.
command-description-bin =
    Подсчитывает, сколько раз встречается каждый уникальный входной элемент.
command-description-extremes =
    Чередует элементы с двух концов списка.
command-description-sortby =
    Упорядочивает входные элементы по возрастанию вычисляемого ключа.
command-description-sortmapby =
    Упорядочивает элементы по возрастанию вычисляемого ключа и заменяет каждый элемент его ключом.
command-description-sort =
    Упорядочивает входные элементы по возрастанию.
command-description-sortdownby =
    Упорядочивает элементы по убыванию вычисляемого ключа.
command-description-sortmapdownby =
    Упорядочивает элементы по убыванию вычисляемого ключа и заменяет каждый элемент его ключом.
command-description-sortdown =
    Упорядочивает входные элементы по убыванию.
command-description-iota =
    Возвращает числа от 1 до N.
command-description-to =
    Возвращает числа от N до M.
command-description-curtick =
    Возвращает текущий игровой тик.
command-description-curtime =
    Возвращает текущее игровое время в виде TimeSpan.
command-description-realtime =
    Возвращает реальное время с момента запуска в виде TimeSpan.
command-description-servertime =
    Возвращает текущее игровое время сервера в виде TimeSpan. При вызове на сервере возвращает ноль.
command-description-replace =
    Заменяет переданные сущности указанным прототипом. Сохраняет только положение и поворот.
command-description-allcomps =
    Возвращает все компоненты указанной сущности.
command-description-entitysystemupdateorder-tick =
    Показывает порядок обновления систем сущностей за игровой тик.
command-description-entitysystemupdateorder-frame =
    Показывает порядок обновления систем сущностей за кадр.
command-description-more =
    Печатает содержимое $more с остатком вывода последней команды Toolshed.
command-description-ModulusCommand =
    Выполняет операцию по модулю для двух значений. Для большинства типов результатом будет остаток от деления. Подробности зависят от типа C#.
command-description-ModVecCommand =
    Выполняет операцию по модулю для каждого входного значения с указанным правым операндом.
command-description-BitAndNotCommand =
    Выполняет побитовое И с инверсией правого операнда.
command-description-bitornot =
    Выполняет побитовое ИЛИ с инверсией правого операнда.
command-description-BitXnorCommand =
    Выполняет инверсию результата побитового исключающего ИЛИ.
command-description-BitNotCommand =
    Выполняет побитовое НЕ.
command-description-abs =
    Вычисляет абсолютное значение.
command-description-average =
    Вычисляет среднее арифметическое входных значений.
command-description-bibytecount =
    Возвращает размер представления значения IBinaryInteger в байтах. Результат может отличаться от sizeof.
command-description-shortestbitlength =
    Возвращает минимальное число бит для представления входного значения.
command-description-countleadzeros =
    Подсчитывает ведущие нулевые биты.
command-description-counttrailingzeros =
    Подсчитывает конечные нулевые биты.
command-description-fpi =
    Число π (3,14159…) типа float.
command-description-fe =
    Число e (2,71828…) типа float.
command-description-ftau =
    Число τ (6,28318…) типа float.
command-description-fepsilon =
    Значение Epsilon типа float, равное 1,4 × 10⁻⁴⁵.
command-description-dpi =
    Число π (3,14159…) типа double.
command-description-de =
    Число e (2,71828…) типа double.
command-description-dtau =
    Число τ (6,28318…) типа double.
command-description-depsilon =
    Значение Epsilon типа double, равное 4,9406564584124654 × 10⁻³²⁴.
command-description-hpi =
    Число π (3,14…) типа Half.
command-description-he =
    Число e (2,71…) типа Half.
command-description-htau =
    Число τ (6,28…) типа Half.
command-description-hepsilon =
    Значение Epsilon типа Half, равное 5,9604645 × 10⁻⁸.
command-description-floor =
    Округляет число вниз до целого.
command-description-ceil =
    Округляет число вверх до целого.
command-description-round =
    Округляет число.
command-description-trunc =
    Отбрасывает дробную часть.
command-description-round2frac =
    Округляет число до указанного количества знаков после запятой.
command-description-exponentbytecount =
    Возвращает число байтов для хранения показателя степени.
command-description-significandbytecount =
    Возвращает число байтов для хранения значащей части числа.
command-description-significandbitcount =
    Возвращает точное число бит в значащей части числа.
command-description-exponentshortestbitcount =
    Возвращает минимальное число бит для хранения показателя степени.
command-description-stepnext =
    Возвращает следующее представимое значение с плавающей запятой, прибавляя единицу к значащей части с переносом.
command-description-stepprev =
    Возвращает предыдущее представимое значение с плавающей запятой, вычитая единицу из значащей части с заёмом.
command-description-checkedto =
    Преобразует число в указанный тип. При невозможности преобразования выдаёт ошибку.
command-description-saturateto =
    Преобразует число в указанный тип, ограничивая его диапазоном этого типа. Например, из 382 получается byte со значением 255.
command-description-truncto =
    Преобразует число в указанный тип с усечением. Для целых чисел преобразует биты с расширением знака.
command-description-iscanonical =
    Проверяет, записано ли входное значение в канонической форме.
command-description-iscomplex =
    Проверяет, является ли входное значение комплексным числом. Проверяется само значение.
command-description-iseven =
    Проверяет, чётное ли входное число. К пакетам JavaScript отношения не имеет.
command-description-isodd =
    Проверяет, нечётное ли входное число.
command-description-isfinite =
    Проверяет, конечно ли входное значение.
command-description-isimaginary =
    Проверяет, является ли значение чисто мнимым числом, у которого нет действительной части.
command-description-isinfinite =
    Проверяет, бесконечно ли входное значение.
command-description-isinteger =
    Проверяет, является ли значение целым числом, независимо от его типа.
command-description-isnan =
    Проверяет, равно ли значение NaN. Это специальное значение чисел с плавающей запятой.
command-description-isnegative =
    Проверяет, отрицательно ли входное число.
command-description-ispositive =
    Проверяет, положительно ли входное число.
command-description-isreal =
    Проверяет, является ли значение действительным числом, у которого нет мнимой части.
command-description-issubnormal =
    Проверяет, является ли значение субнормальным числом.
command-description-iszero =
    Проверяет, равно ли входное число нулю.
command-description-pow =
    Возводит левый операнд в степень, заданную правым.
command-description-sqrt =
    Вычисляет квадратный корень из входного числа.
command-description-cbrt =
    Вычисляет кубический корень из входного числа.
command-description-root =
    Вычисляет корень степени N из входного числа.
command-description-hypot =
    Вычисляет гипотенузу прямоугольного треугольника по катетам A и B.
command-description-sin =
    Вычисляет синус входного числа.
command-description-sinpi =
    Умножает входное число на π и вычисляет синус.
command-description-asin =
    Вычисляет арксинус входного числа.
command-description-asinpi =
    Вычисляет арксинус входного числа в долях π.
command-description-cos =
    Вычисляет косинус входного числа.
command-description-cospi =
    Умножает входное число на π и вычисляет косинус.
command-description-acos =
    Вычисляет арккосинус входного числа.
command-description-acospi =
    Вычисляет арккосинус входного числа в долях π.
command-description-tan =
    Вычисляет тангенс входного числа.
command-description-tanpi =
    Умножает входное число на π и вычисляет тангенс.
command-description-atan =
    Вычисляет арктангенс входного числа.
command-description-atanpi =
    Вычисляет арктангенс входного числа в долях π.
command-description-iterate =
    Последовательно применяет функцию N раз, каждый раз передавая ей предыдущий результат. Возвращает все промежуточные результаты.
command-description-pick =
    Выбирает случайное значение из переданной последовательности.
command-description-tee =
    Передаёт входное значение в блок, игнорирует результат блока и продолжает работу с исходным значением.
command-description-cmd-info =
    Возвращает CommandSpec указанной команды. При отдельном вызове выводит справку по этой команде.
command-description-comp-rm =
    Удаляет указанный компонент у сущности.

command-description-overlay-toggle = Переключить оверлей
command-description-overlay-add = Добавить оверлей (если он ещё не существует)
command-description-overlay-remove = Удалить оверлей
