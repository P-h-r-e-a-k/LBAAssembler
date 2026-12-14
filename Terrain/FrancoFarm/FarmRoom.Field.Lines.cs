namespace LBAAssembler.Terrain.FrancoFarm;

// The clockwork hens' quest's lines (the user, 2026-12-14: "We should always create story line around the farm area"), after the farm's
// people's own in the Francos' text file (FarmLine's order: Lines, then these). The manager's ask and his thanks are the story script's
// (docs/LBRA_STORY_SCRIPT.md, chapter 7); the rest are the field's. English, French, German, Spanish, Italian, Portuguese.
internal static partial class FarmRoom
{
    internal static readonly string[][] HenLines =
    {
        // ManagerAsk: the manager, Q_HENS 0 (then 1)
        new[]
        {
            "Somebody let the old clockwork hens out of their shed and wound every one of them up. Ten of them, loose in the barley field, eating it bare! Stop them, Twinsen, before there's nothing left. Shoot them if you must: they're only clockwork.",
            "Quelqu'un a fait sortir les vieilles poules mécaniques de leur poulailler et les a toutes remontées. Dix poules, lâchées dans le champ d'orge, en train de tout dévorer ! Arrête-les, Twinsen, avant qu'il ne reste plus rien. Tire-leur dessus s'il le faut : ce ne sont que des mécaniques.",
            "Jemand hat die alten Uhrwerkhühner aus ihrem Stall gelassen und jedes einzelne aufgezogen. Zehn Stück, frei im Gerstenfeld, und sie fressen es kahl! Halte sie auf, Twinsen, bevor nichts mehr übrig ist. Schieß auf sie, wenn es sein muss: Es sind nur Uhrwerke.",
            "Alguien ha sacado a las viejas gallinas de cuerda de su gallinero y les ha dado cuerda a todas. ¡Diez gallinas sueltas en el campo de cebada, dejándolo pelado! Detenlas, Twinsen, antes de que no quede nada. Dispárales si hace falta: solo son de cuerda.",
            "Qualcuno ha fatto uscire le vecchie galline a molla dal pollaio e le ha caricate tutte. Dieci galline, libere nel campo d'orzo, che lo stanno spogliando! Fermale, Twinsen, prima che non resti più niente. Sparagli pure, se serve: sono soltanto meccanismi.",
            "Alguém soltou as velhas galinhas de corda do galinheiro e deu corda a todas. Dez galinhas à solta no campo de cevada, a comê-lo até ao chão! Trava-as, Twinsen, antes que não sobre nada. Dispara contra elas, se for preciso: são só de corda.",
        },
        // ManagerRemind: the manager, Q_HENS 1
        new[]
        {
            "Ten hens, Twinsen, in the barley field. Take the main aisle east to the gate at its end, and don't let them strip it bare.",
            "Dix poules, Twinsen, dans le champ d'orge. Prends l'allée principale vers l'est jusqu'au portail tout au bout, et ne les laisse pas tout dévorer.",
            "Zehn Hühner, Twinsen, im Gerstenfeld. Nimm den Hauptgang nach Osten bis zum Gatter an seinem Ende, und lass sie das Feld nicht kahl fressen.",
            "Diez gallinas, Twinsen, en el campo de cebada. Sigue el pasillo principal hacia el este hasta la cancela del fondo, y no dejes que lo dejen pelado.",
            "Dieci galline, Twinsen, nel campo d'orzo. Prendi la corsia principale verso est fino al cancello in fondo, e non lasciare che lo spoglino.",
            "Dez galinhas, Twinsen, no campo de cevada. Segue pelo corredor principal para leste até à cancela ao fundo, e não as deixes comê-lo até ao chão.",
        },
        // ManagerThanks: the manager, Q_HENS 2 (then 3)
        new[]
        {
            "All ten! And look what was jammed in the last one's works: an old Sup coin. The night the tanker went, someone wound them up and let them loose, and the whole village was out chasing hens till dawn. Nobody was watching the refinery.",
            "Toutes les dix ! Et regarde ce qui était coincé dans le mécanisme de la dernière : une vieille pièce sup. La nuit où le camion-citerne a disparu, quelqu'un les a remontées et lâchées, et tout le village a couru après les poules jusqu'à l'aube. Personne ne surveillait la raffinerie.",
            "Alle zehn! Und sieh mal, was im Werk des letzten klemmte: eine alte Sup-Münze. In der Nacht, als der Tankwagen verschwand, hat jemand sie aufgezogen und losgelassen, und das ganze Dorf hat bis zum Morgengrauen Hühner gejagt. Niemand hat auf die Raffinerie aufgepasst.",
            "¡Las diez! Y mira lo que estaba atascado en el mecanismo de la última: una vieja moneda sup. La noche en que desapareció el camión cisterna, alguien les dio cuerda y las soltó, y todo el pueblo estuvo persiguiendo gallinas hasta el amanecer. Nadie vigilaba la refinería.",
            "Tutte e dieci! E guarda cos'era incastrato nel meccanismo dell'ultima: una vecchia moneta sup. La notte in cui sparì l'autocisterna, qualcuno le caricò e le liberò, e tutto il villaggio rincorse galline fino all'alba. Nessuno sorvegliava la raffineria.",
            "As dez! E olha o que estava encravado no mecanismo da última: uma velha moeda sup. Na noite em que o camião-cisterna desapareceu, alguém lhes deu corda e as soltou, e a aldeia inteira andou atrás de galinhas até de madrugada. Ninguém estava a vigiar a refinaria.",
        },
        // ManagerAfter: the manager, Q_HENS 3
        new[]
        {
            "The barley is growing back, and what's left of the hens is in a bucket with a new padlock on the shed. That Sup coin is on my desk. One of these days somebody will tell me whose pocket it fell out of.",
            "L'orge repousse, et ce qui reste des poules est dans un seau, avec un cadenas neuf au poulailler. La pièce sup est sur mon bureau. Un de ces jours, quelqu'un me dira de quelle poche elle est tombée.",
            "Die Gerste wächst nach, und was von den Hühnern übrig ist, liegt in einem Eimer, mit einem neuen Vorhängeschloss am Stall. Die Sup-Münze liegt auf meinem Schreibtisch. Eines Tages wird mir jemand sagen, aus wessen Tasche sie gefallen ist.",
            "La cebada vuelve a crecer, y lo que queda de las gallinas está en un cubo, con un candado nuevo en el gallinero. La moneda sup está en mi mesa. Un día de estos alguien me dirá de qué bolsillo se cayó.",
            "L'orzo sta ricrescendo, e quel che resta delle galline è in un secchio, con un lucchetto nuovo al pollaio. La moneta sup è sulla mia scrivania. Uno di questi giorni qualcuno mi dirà da quale tasca è caduta.",
            "A cevada está a crescer de novo, e o que resta das galinhas está num balde, com um cadeado novo no galinheiro. A moeda sup está na minha secretária. Um dia destes alguém me há de dizer de que bolso caiu.",
        },
        // FieldGist: the field's gardener as Twinsen comes in, Q_HENS 0 (then 1)
        new[]
        {
            "Twinsen! Somebody wound up all ten of the old clockwork hens and let them out, and they're eating the barley down to the soil. Stop them before the field is bare! Anything that hits one will do: they're only clockwork.",
            "Twinsen ! Quelqu'un a remonté les dix vieilles poules mécaniques et les a lâchées, et elles dévorent l'orge jusqu'à la terre. Arrête-les avant que le champ soit nu ! Tout ce qui les touche fera l'affaire : ce ne sont que des mécaniques.",
            "Twinsen! Jemand hat alle zehn alten Uhrwerkhühner aufgezogen und freigelassen, und sie fressen die Gerste bis auf die Erde ab. Halte sie auf, bevor das Feld kahl ist! Alles, was sie trifft, genügt: Es sind nur Uhrwerke.",
            "¡Twinsen! Alguien ha dado cuerda a las diez viejas gallinas mecánicas y las ha soltado, y se están comiendo la cebada hasta la tierra. ¡Detenlas antes de que el campo quede pelado! Cualquier cosa que las golpee servirá: solo son de cuerda.",
            "Twinsen! Qualcuno ha caricato tutte e dieci le vecchie galline a molla e le ha liberate, e stanno mangiando l'orzo fino alla terra. Fermale prima che il campo sia spoglio! Qualunque cosa le colpisca va bene: sono soltanto meccanismi.",
            "Twinsen! Alguém deu corda às dez velhas galinhas mecânicas e soltou-as, e estão a comer a cevada até à terra. Trava-as antes que o campo fique rapado! Qualquer coisa que lhes acerte serve: são só de corda.",
        },
        // FieldGo: the field's gardener as Twinsen comes in, Q_HENS 1
        new[]
        {
            "There they are, all ten of them. Stop them before they strip the field bare!",
            "Les voilà, toutes les dix. Arrête-les avant qu'elles ne mettent le champ à nu !",
            "Da sind sie, alle zehn. Halte sie auf, bevor sie das Feld kahl fressen!",
            "Ahí están, las diez. ¡Detenlas antes de que dejen el campo pelado!",
            "Eccole lì, tutte e dieci. Fermale prima che spoglino il campo!",
            "Ali estão elas, as dez. Trava-as antes que deixem o campo rapado!",
        },
        // FieldLend: after either, when Twinsen has no ball of his own and the farm's is lent him
        new[]
        {
            "Nothing to throw? Here, take the farm's old scaring ball. Throw it at them and it comes back to your hand. I'll have it back at the door when you go.",
            "Rien à lancer ? Tiens, prends la vieille balle d'effarouchement de la ferme. Lance-la sur elles, elle te revient dans la main. Tu me la rendras à la porte en partant.",
            "Nichts zum Werfen? Hier, nimm den alten Scheuchball vom Hof. Wirf ihn auf sie, er kommt in deine Hand zurück. An der Tür gibst du ihn mir wieder, wenn du gehst.",
            "¿Nada que lanzar? Toma, llévate la vieja bola de espantar de la granja. Lánzasela y vuelve a tu mano. Me la devuelves en la puerta cuando te vayas.",
            "Niente da lanciare? Tieni, prendi la vecchia palla scacciagalline della fattoria. Lanciagliela e ti torna in mano. Me la ridai alla porta quando te ne vai.",
            "Nada para atirar? Toma, leva a velha bola de espantar da quinta. Atira-lha e ela volta-te à mão. Devolves-ma à porta quando saíres.",
        },
        // FieldSown: the field eaten bare; the round starts again after it
        new[]
        {
            "Bare! Every last ear. Stand back, I'll sow it again... there. It grows fast under these lamps. And the hens have wound themselves back up, the lot of them. Once more, Twinsen!",
            "Nu ! Jusqu'au dernier épi. Recule, je ressème... voilà. Ça pousse vite sous ces lampes. Et les poules se sont remontées toutes seules, toutes autant qu'elles sont. Encore une fois, Twinsen !",
            "Kahl! Bis auf die letzte Ähre. Tritt zurück, ich säe neu aus... so. Unter diesen Lampen wächst es schnell. Und die Hühner haben sich wieder aufgezogen, alle miteinander. Noch einmal, Twinsen!",
            "¡Pelado! Hasta la última espiga. Aparta, que lo siembro otra vez... ya está. Crece rápido bajo estas lámparas. Y las gallinas se han vuelto a dar cuerda, todas ellas. ¡Otra vez, Twinsen!",
            "Spoglio! Fino all'ultima spiga. Fatti indietro, lo risemino... ecco. Cresce in fretta sotto queste lampade. E le galline si sono ricaricate da sole, tutte quante. Ancora una volta, Twinsen!",
            "Rapado! Até à última espiga. Afasta-te, vou semear outra vez... pronto. Cresce depressa debaixo destas lâmpadas. E as galinhas voltaram a dar corda a si próprias, todas elas. Outra vez, Twinsen!",
        },
        // FieldAllTen: the tenth hen down
        new[]
        {
            "That's the tenth! Listen to that: not a tick. Go and tell the manager on the grow floor. He'll want to see what was jammed in that last one.",
            "Et de dix ! Écoute-moi ça : plus un tic-tac. Va le dire au gérant, à l'étage des cultures. Il voudra voir ce qui était coincé dans la dernière.",
            "Das war das zehnte! Hör dir das an: kein einziges Ticken. Geh und sag es dem Verwalter auf dem Pflanzboden. Er wird sehen wollen, was in dem letzten klemmte.",
            "¡Esa es la décima! Escucha: ni un tictac. Ve a decírselo al encargado, en la planta de cultivo. Querrá ver lo que estaba atascado en la última.",
            "E dieci! Senti che roba: nemmeno un tic-tac. Vai a dirlo al fattore, al piano delle colture. Vorrà vedere cos'era incastrato nell'ultima.",
            "Lá vai a décima! Ouve só: nem um tique-taque. Vai dizer ao capataz, no piso das culturas. Ele vai querer ver o que estava encravado na última.",
        },
        // FieldTalkRound: the field's gardener on Action while the hens are loose
        new[]
        {
            "Don't chase them, they never run. Wait for one to stop and peck, then let fly. And watch the barley: when it's all gone, we start again.",
            "Ne leur cours pas après, elles ne se sauvent jamais. Attends qu'une s'arrête pour picorer, puis vise. Et surveille l'orge : quand il n'y en a plus, on recommence.",
            "Jag ihnen nicht nach, sie laufen nie weg. Warte, bis eins stehen bleibt und pickt, dann wirf. Und behalte die Gerste im Auge: Wenn alles weg ist, fangen wir von vorn an.",
            "No las persigas, nunca huyen. Espera a que una se pare a picotear y entonces dispara. Y vigila la cebada: cuando no quede nada, volvemos a empezar.",
            "Non rincorrerle, non scappano mai. Aspetta che una si fermi a beccare, poi tira. E tieni d'occhio l'orzo: quando è finito, si ricomincia.",
            "Não corras atrás delas, nunca fogem. Espera que uma pare a debicar e depois atira. E vai vendo a cevada: quando acabar toda, começamos outra vez.",
        },
        // FieldTalkAfter: the same once all ten are down
        new[]
        {
            "Quiet, isn't it? Just the lamps humming and the barley growing. I've swept up a bucket of cogs already. The mechanic says he can build two new hens out of them, heaven help us.",
            "C'est calme, hein ? Juste les lampes qui bourdonnent et l'orge qui pousse. J'ai déjà balayé un seau de rouages. Le mécano dit qu'il peut en refaire deux poules neuves, le ciel nous protège.",
            "Still, nicht wahr? Nur die Lampen summen, und die Gerste wächst. Ich habe schon einen Eimer Zahnräder zusammengefegt. Der Mechaniker sagt, er kann daraus zwei neue Hühner bauen, der Himmel steh uns bei.",
            "Qué tranquilidad, ¿verdad? Solo el zumbido de las lámparas y la cebada creciendo. Ya he barrido un cubo de engranajes. El mecánico dice que puede montar dos gallinas nuevas con ellos, que el cielo nos ampare.",
            "Che pace, eh? Solo le lampade che ronzano e l'orzo che cresce. Ho già spazzato un secchio di ingranaggi. Il meccanico dice che ci può costruire due galline nuove, il cielo ci aiuti.",
            "Que sossego, não é? Só as lâmpadas a zumbir e a cevada a crescer. Já varri um balde de rodas dentadas. O mecânico diz que consegue montar duas galinhas novas com elas, valha-nos o céu.",
        },
        // GardenerHens: the grow floor's gardener while the hens are loose and Twinsen has been asked (Q_HENS 1)
        new[]
        {
            "Have you heard? The old clockwork hens are loose in the barley field, through the gate at the east end of the main aisle. If they get in here next, my lettuces are done for.",
            "Tu as entendu ? Les vieilles poules mécaniques sont lâchées dans le champ d'orge, par le portail au bout est de l'allée principale. Si elles entrent ici ensuite, c'en est fini de mes laitues.",
            "Hast du es gehört? Die alten Uhrwerkhühner sind los im Gerstenfeld, durch das Gatter am Ostende des Hauptgangs. Wenn sie als Nächstes hier hereinkommen, ist es um meinen Salat geschehen.",
            "¿Te has enterado? Las viejas gallinas de cuerda andan sueltas por el campo de cebada, pasando la cancela del extremo este del pasillo principal. Si luego entran aquí, adiós a mis lechugas.",
            "Hai sentito? Le vecchie galline a molla sono libere nel campo d'orzo, oltre il cancello in fondo alla corsia principale, a est. Se poi entrano qui, addio alle mie lattughe.",
            "Já soubeste? As velhas galinhas de corda andam à solta no campo de cevada, pela cancela na ponta leste do corredor principal. Se a seguir entrarem aqui, adeus às minhas alfaces.",
        },
    };
}
