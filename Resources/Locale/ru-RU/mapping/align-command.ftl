cmd-align-desc =
    Автоматически выравнивает все закреплённые шлюзы, двери, пожарные шлюзы и т. п.
    по соседним конструкциям.

    Используйте параметр [dry run], чтобы выполнить проверку, ничего не поворачивая.
cmd-align-help = Использование: {$command} [MapID] [dry run?]
cmd-align-no-release = Нельзя использовать эту команду, если игра запущена в конфигурации RELEASE.
cmd-align-hint-id = MapID
cmd-align-hint-dry = dry run?
cmd-align-feedback-none = {$dry ->
[true] ПРОБНЫЙ ЗАПУСК: не найдено
*[false] Не найдено
} объектов, совместимых с AlignerSystem!
cmd-align-feedback-good = {$dry ->
[true] ПРОБНЫЙ ЗАПУСК: не найдено
*[false] Не найдено
} невыровненных объектов.
cmd-align-feedback = {$dry ->
[true] ПРОБНЫЙ ЗАПУСК: найдено
*[false] Найдено и исправлено
} {$fixed ->
[one] невыровненных объектов: 1.
*[else] невыровненных объектов: {$fixed}.
}
