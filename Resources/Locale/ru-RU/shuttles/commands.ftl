# FTLdiskburner
cmd-ftldisk-desc = Создаёт диск FTL-координат для перелёта на карту, на которой находится указанный EntityID
cmd-ftldisk-help = ftldisk [EntityID]

cmd-ftldisk-no-transform = У сущности { $destination } нет компонента Transform!
cmd-ftldisk-no-map = У сущности { $destination } нет карты!
cmd-ftldisk-no-map-comp = Сущность { $destination } каким-то образом находится на карте { $map } без компонента карты.
cmd-ftldisk-map-not-init = Сущность { $destination } находится на карте { $map }, которая не инициализирована! Убедитесь, что её безопасно инициализировать, затем сначала инициализируйте карту, иначе игроки застрянут на месте!
cmd-ftldisk-map-paused = Сущность { $desintation } находится на карте { $map }, которая приостановлена! Сначала снимите карту с паузы, иначе игроки застрянут на месте.
cmd-ftldisk-planet = Сущность { $desintation } находится на планетарной карте { $map } и потребует FTL-точку. Она может уже существовать.
cmd-ftldisk-already-dest-not-enabled = Сущность { $destination } находится на карте { $map }, у которой уже есть FTLDestinationComponent, но он не включён! Задайте это вручную для безопасности.
cmd-ftldisk-requires-ftl-point = Сущность { $destination } находится на карте { $map }, для перелёта к которой нужна FTL-точка! Она может уже существовать.

cmd-ftldisk-hint = netID карты
