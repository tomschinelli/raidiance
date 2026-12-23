# Network cases

Walk through these cases for every change to what the computers of a Party send each other, or to when a Raid starts or ends. A case that friends are likely to run into in a normal Raid gets a test, and the report of the work names it. For each other case, one line in the report is enough: why it cannot happen, or what goes wrong, as a known flaw (see **How careful to be** in `CLAUDE.md`).

The multiplayer check runs on one PC, where answers arrive almost at once, so a case only shows if a session plays it on purpose. Each example is a bug that passed every check and was found in review.

- **Second input before the answer**: a player acts again while their computer still shows the old state. A quick second press of E was lost, because the client waited for the Host to say that the first Revive had ended.
- **Press and release in one frame**: both reach the Host, in the order in which they happened. A tap of E started a Revive that nobody held.
- **Silence with keys held**: the connection breaks while a player walks and shoots. The Host kept applying the last input for up to 10 seconds.
- **Own freeze**: a player's game stands still for some seconds, and all that happened meanwhile arrives at once. A Host who had left normally was reported as "Connection lost".
- **Late message**: something arrives after the state it belongs to has ended. "Downed" could show over the Lobby.
- **Leaving halfway**: anyone involved, the Host included, leaves, freezes or disconnects during it. The others learn what they are waiting for.
- **Timer that outlives its Raid**: a delay begins in one Raid and ends in the Lobby or in the next Raid.

Let a probe press and release keys only where its script says so. A probe that released E in every frame hid the tap bug.
