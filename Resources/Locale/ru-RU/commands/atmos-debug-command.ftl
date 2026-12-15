cmd-atvrange-desc = Задаёт диапазон отладки атмосферы (два числа: начало [красный] и конец [синий])
cmd-atvrange-help = Использование: { $command } <start> <end>
cmd-atvrange-error-start = Неверное число НАЧАЛО
cmd-atvrange-error-end = Неверное число КОНЕЦ
cmd-atvrange-error-zero = Масштаб не может быть нулевым, так как это вызовет деление на ноль в AtmosDebugOverlay.

cmd-atvmode-desc = Задаёт режим отладки атмосферы. Автоматически сбрасывает масштаб.
cmd-atvmode-help = Использование: { $command } <TotalMoles/GasMoles/Temperature> [<gas ID (for GasMoles)>]
cmd-atvmode-error-invalid = Недопустимый режим
cmd-atvmode-error-target-gas = Для этого режима необходимо указать целевой газ.
cmd-atvmode-error-out-of-range = ID газа не удаётся распознать или он вне диапазона.
cmd-atvmode-error-info = Для этого режима дополнительная информация не требуется.

cmd-atvcbm-desc = Меняет красный/зелёный/синий на оттенки серого
cmd-atvcbm-help = Использование: { $command } <true/false>
cmd-atvcbm-error = Недопустимый флаг
