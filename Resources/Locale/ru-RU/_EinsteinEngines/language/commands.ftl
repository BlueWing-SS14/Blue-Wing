command-list-langs-desc = Показывает языки, на которых ваша сущность может говорить в данный момент.

command-list-langs-help = Использование: {$command}

command-saylang-desc = Отправляет сообщение на определённом языке. Выбрать язык можно по его названию или номеру в списке языков.

command-saylang-help = Использование: {$command} <id языка> <сообщение>. Пример: {$command} TauCetiBasic "Привет, мир!". Пример: {$command} 1 "Привет, мир!"

command-language-select-desc = Выбирает текущий язык речи вашей сущности. Можно использовать название языка или его номер в списке языков.

command-language-select-help = Использование: {$command} <id языка>. Пример: {$command} 1. Пример: {$command} TauCetiBasic

command-language-spoken = Говорит:

command-language-understood = Понимает:

command-language-current-entry = {$id}. {$language} — {$name} (текущий)

command-language-entry = {$id}. {$language} — {$name}

command-language-invalid-number = Номер языка должен быть от 0 до {$total}. Можно также использовать название языка.

command-language-invalid-language = Языка {$id} не существует, или вы не можете на нём говорить.

command-description-language-add = Добавляет новый язык переданной сущности. Два последних аргумента показывают, должна ли она говорить на нём и понимать его. Пример: 'self language:add "SolCommon" true true'

command-description-language-rm = Удаляет язык у переданной сущности. Работает так же, как language:add. Пример: 'self language:rm "TauCetiBasic" true true'.

command-description-language-lsspoken = Выводит все языки, на которых может говорить сущность. Пример: 'self language:lsspoken'

command-description-language-lsunderstood = Выводит все языки, которые понимает сущность. Пример команды — self language:lsunderstood.

command-description-translator-addlang = Добавляет новый целевой язык переданному переводчику. Подробнее см. language:add.

command-description-translator-rmlang = Удаляет целевой язык у переданного переводчика. Подробнее см. language:rm.

command-description-translator-addrequired = Добавляет переданному переводчику новый обязательный язык. Пример: 'ent 1234 translator:addrequired "TauCetiBasic"'

command-description-translator-rmrequired = Удаляет у переданного переводчика обязательный язык. Пример: 'ent 1234 translator:rmrequired "TauCetiBasic"'

command-description-translator-lsspoken = Выводит все языки речи переданного переводчика. Пример: 'ent 1234 translator:lsspoken'

command-description-translator-lsunderstood = Выводит все языки, которые понимает указанный переводчик. Пример команды — ent 1234 translator:lsunderstood.

command-description-translator-lsrequired = Выводит все обязательные языки переданного переводчика. Пример: 'ent 1234 translator:lsrequired'

command-language-error-this-will-not-work = Это не сработает.

command-language-error-not-a-translator = Сущность {$entity} не является переводчиком.
