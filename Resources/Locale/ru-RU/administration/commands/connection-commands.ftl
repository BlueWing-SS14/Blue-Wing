## Strings for the "grant_connect_bypass" command.

cmd-grant_connect_bypass-desc = Временно позволяет пользователю обойти обычные проверки подключения.
cmd-grant_connect_bypass-help = Использование: grant_connect_bypass <пользователь> [длительность в минутах]
    Временно разрешает пользователю подключаться в обход обычных проверок.
    Разрешение действует только на этом сервере. Срок по умолчанию — один час.
    Пользователь сможет войти, даже если его нет в белом списке, включён режим «Бункер» или сервер заполнен.

cmd-grant_connect_bypass-arg-user = <пользователь>
cmd-grant_connect_bypass-arg-duration = [длительность в минутах]

cmd-grant_connect_bypass-invalid-args = Ожидалось 1 или 2 аргумента
cmd-grant_connect_bypass-unknown-user = Не удалось найти пользователя «{ $user }»
cmd-grant_connect_bypass-invalid-duration = Недопустимая длительность «{ $duration }»

cmd-grant_connect_bypass-success = Обход успешно добавлен для пользователя «{ $user }»
