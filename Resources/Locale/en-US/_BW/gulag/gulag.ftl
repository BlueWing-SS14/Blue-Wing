ent-GulagOreProcessor = labor camp ore processor
    .desc = Insert ore to reduce your sentence.

gulag-greetings-message = You have been sent to the correctional labor camp for rule violations. Mine ore and insert it into the processor to reduce your sentence. Remaining time: { $hours } h.
gulag-released-message = Your sentence is over. You have been released from the labor camp.
gulag-sentence-updated-message = Your sentence has been updated. Remaining time: { $hours } h.
gulag-prisoner-name = Prisoner { $banId }
gulag-ban-time-changed =
    { $minutes ->
        [0] Your sentence has been reduced by { $seconds } sec.
       *[other]
            { $seconds ->
                [0] Your sentence has been reduced by { $minutes } min.
               *[other] Your sentence has been reduced by { $minutes } min. { $seconds } sec.
            }
    }

gulag-ore-no-credit = Your ban is not tied to your account, so it cannot be worked off.

gulag-chat-join-message = Welcome to the server. Because of your violations, you can work off your ban through labor. When connecting during an active round, you will be sent to the correctional labor camp, where mining ore shortens your time. Killing another prisoner adds one day. Good luck.
gulag-ooc-blocked = You cannot use OOC chat while serving a gulag sentence.

gulag-map-name = Gulag
gulag-grid-name = Correctional Mining Facility
