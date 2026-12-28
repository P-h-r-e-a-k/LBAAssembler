namespace LBAAssembler.Terrain;

// Francos's retold lines (IslandRetell): the game's text each replaces, then its words in English, French, German, Spanish,
// Italian, Portuguese -- TEXT.HQR's own order. Written for the story of docs/LBRA_WALKTHROUGH.md (2026-11-03).
internal static partial class IslandRetell
{
    public static readonly (int Retail, string[] Words)[] Francos =
    {
        (11, new[]
        {
            "And today nobody knows who bought that tanker. And everyone's digging for gazogem all over the place, hoping he'll buy theirs!! But didn't he write it down somewhere?",
            "Et aujourd'hui personne ne sait qui a acheté cette citerne. Et tout le monde creuse partout pour trouver du gazogem, en espérant qu'il achètera le sien !! Mais il ne l'a pas noté quelque part ?",
            "Und heute weiß niemand, wer diesen Tanker gekauft hat. Deswegen graben alle überall nach GazoGem, in der Hoffnung, daß er ihres kauft!! Aber hat er sich das denn nirgends notiert?",
            "Y hoy nadie sabe quién compró esa cisterna. ¡¡Y todo el mundo anda cavando por todas partes buscando gazogem, con la esperanza de que les compre el suyo!! ¿Pero no lo apuntó en algún sitio?",
            "E oggi nessuno sa chi abbia comprato quella cisterna. E tutti scavano dappertutto in cerca di gazogem, sperando che compri il loro!! Ma non l'ha scritto da qualche parte?",
            "E hoje ninguém sabe quem comprou aquele navio-tanque. E todo mundo está cavando atrás de gasógeno por toda parte, esperando que ele compre o seu!! Mas ele não deixou nada escrito?",
        }),
        (18, new[]
        {
            "But I beat him, you know, your brother! On his own track!!!",
            "Mais je l'ai battu moi, vot' frérot ! Sur son propre circuit !!!",
            "Aber ich habe ihn doch geschlagen, Ihren Bruder! Auf seiner eigenen Strecke!!!",
            "¡¡¡Pero si le he ganado yo, a su hermano! ¡En su propio circuito!!!",
            "Ma l'ho battuto io, sa, suo fratello! Sulla sua pista!!!",
            "Mas eu o venci, sabe, o seu irmão! Na pista dele!!!",
        }),
        (25, new[]
        {
            "Wackos! A bunch of wackos live in this village, and now they've got a race track too. Even the birds are stupid. Especially this owl who came to roost here. It quietly took possession of this niche, and now it's his home.",
            "Des fous ! Ils sont tous fous dans ce village, et maintenant ils ont même un circuit. Même les oiseaux sont stupides. Surtout cette chouette qu'est venue s'installer ici. Elle a tranquillement pris possession d'une niche, c'est devenu chez elle.",
            "Verrückte! In diesem Dorf leben lauter Verrückte, und jetzt haben sie auch noch eine Rennstrecke. Sogar die Vögel sind dumm. Vor allem diese Eule, die hierhergezogen ist. Hat sich in aller Ruhe diese Nische genommen, und jetzt wohnt sie dort.",
            "¡Locos! En este pueblo están todos locos, y ahora encima tienen un circuito. Hasta los pájaros son tontos. Sobre todo esta lechuza que ha venido a quedarse. Se ha metido en este hueco, sin más, y ha hecho de él su casa.",
            "Pazzi! In questo paese sono tutti pazzi, e adesso hanno anche una pista. Perfino gli uccelli sono stupidi. Soprattutto questa civetta che si è piazzata qui. Ha preso tranquillamente possesso di una buca, e adesso è casa sua.",
            "Malucos! Um bando de malucos vive nessa vila, e agora eles têm até uma pista de corrida. Até os pássaros são burros. Principalmente essa coruja que veio se instalar aqui. Ela ocupou tranqüilamente um nicho, que já ficou sendo sua casa.",
        }),
        (255, new[]
        {
            "Since everyone started digging for gazogem, I've turned the bazaar into a prospector's shop. Pick-axes, mostly.",
            "Depuis que tout le monde creuse pour trouver du gazogem, j'ai transformé mon bazar en magasin de prospecteur. Surtout des pioches.",
            "Seit alle nach GazoGem graben, habe ich meinen Kramladen in einen Schatzsucherladen umgewandelt. Vor allem Hacken.",
            "Desde que todo el mundo anda buscando gazogem, he transformado mi bazar en tienda de buscadores. Sobre todo picos.",
            "Da quando tutti scavano in cerca di gazogem, ho trasformato il mio bazar in un negozio per cercatori. Zappe, soprattutto.",
            "Desde que todos começaram a cavar atrás de gasógeno, transformei meu bazar em loja de garimpeiro. Enxadas, principalmente.",
        }),
        (256, new[]
        {
            "If you want to buy something from me, you just have to stand in front of it and do \"ACTION\". No credit for racers.",
            "Si vous voulez m'acheter quelque chose, placez-vous devant et faites \"ACTION\". Pas de crédit pour les pilotes.",
            "Wenn Sie mir was abkaufen wollen, stellen Sie sich davor und drücken \"AKTION\". Kein Kredit für Rennfahrer.",
            "Si quiere comprar algo, sólo tiene que colocarse delante y pulsar \"ACCION\". A los pilotos no se les fía.",
            "Se volete comprare qualcosa, mettetevi davanti e spingete il tasto \"AZIONE\". Niente credito per i piloti.",
            "Se quiser comprar alguma coisa, posicione-se frente a ela e clique em \"AÇÃO\". Nada de fiado para pilotos.",
        }),
        (260, new[]
        {
            "Roger de la Fontaine, he's my brother. He's the local burgermaster you know, and he owns the refinery. Roger, he's been selling gazogem by the tanker without telling anyone who to, ever since the Cup came... Pity, he used to tell me everything. Since the night that tanker went he sleeps in his office at the refinery, with the gate locked.",
            "Roger de la Fontaine, c'est mon frérot. C'est le bourgmestre d'ici, et c'est lui qu'a la raffinerie. Roger il vend du gazogem à la citerne sans dire à personne à qui, depuis que la Coupe est arrivée... Dommage, avant y me disait tout. Depuis la nuit où c'te citerne est partie, y dort dans son bureau à la raffinerie, le portail fermé à clé.",
            "Holger Brunnenschein, das ist mein Bruder. Er ist hier Bürgermeister, weißt du, und ihm gehört die Raffinerie. Seit der Pokal da ist, verkauft Holger GazoGem tankerweise, ohne irgendwem zu verraten, an wen... Schade, früher hat er mir alles erzählt. Seit der Nacht, in der dieser Tanker wegfuhr, schläft er in seinem Büro in der Raffinerie, und das Tor ist abgeschlossen.",
            "Roger de la Fontaine es mi hermano. Es el burgomaestre de aquí, ¿sabe?, y el dueño de la refinería. Desde que llegó la Copa, Roger vende gazogem por cisternas sin decirle a nadie a quién... Qué pena, antes me lo contaba todo. Desde la noche en que se fue esa cisterna duerme en su despacho de la refinería, con la puerta cerrada con llave.",
            "Roger de la Fontaine è mio fratello. E' il borgomastro del paese, sa, e la raffineria è sua. Da quando è arrivata la Coppa, Roger vende gazogem a cisterne intere senza dire a nessuno a chi... Peccato, prima mi raccontava tutto. Dalla notte in cui è partita quella cisterna dorme nel suo ufficio alla raffineria, con il cancello chiuso a chiave.",
            "Roger de la Fontaine é meu irmão. Ele é o prefeito daqui, sabe, e é dono da refinaria. O Roger vende navios-tanque de gasógeno sem dizer a ninguém para quem, desde que a Taça chegou... Pena, antes ele me contava tudo. Desde a noite em que aquele navio-tanque partiu, ele dorme no escritório da refinaria, com o portão trancado.",
        }),
        (261, new[]
        {
            "I don't think so. Anyhow, the closet where he keeps his order book, the one he ornamented with little stuffed monsters from the gas, well, it is locked... Besides, I lost the key. Then...",
            "Je crois pas. Et pis de toute façon, l'armoire où il range son carnet de commandes, celle qu'il a décorée avec des petits monstres du gaz tout empaillés, et ben elle est fermée à clé... Et pis j'ai perdu la clé. Alors...",
            "Glaub' ich nich'. Und außerdem ist der Schrank, in dem er sein Auftragsbuch hat, abgeschlossen, du weißt schon, der, den er mit lauter kleinen ausgestopften Gasmonstern verziert hat... Und ich hab' den Schlüssel verloren... Also...",
            "No creo. De todas formas, el armario donde guarda su libro de pedidos, el que decoró con monstruitos del gas disecados, pues está cerrado con llave... Y además he perdido la llave. Así que...",
            "Non credo. E poi, in ogni caso, l'armadio dove tiene il suo libro degli ordini, quello che ha decorato con dei piccoli mostri del gas impagliati, beh, è chiuso a chiave... E poi... ho perso la chiave. Allora...",
            "Acho que não. E, de qualquer modo, o armário onde ele guarda o livro de encomendas, aquele que ele decorou com pequenos monstros do gás empalhados, está fechado a chave... e eu perdi a chave. Então...",
        }),
        (262, new[]
        {
            "Holy Santa Maria!, somebody really ought to beat him on his own track.",
            "Nom d'un petit verre à moutarde, faut vraiment que quelqu'un le batte sur son propre circuit.",
            "Heilige Maria, wird echt Zeit, daß ihn mal jemand auf seiner eigenen Strecke schlägt.",
            "Por mil pares de narices, alguien tendría que ganarle en su propio circuito.",
            "Santa Maria!, ci vorrebbe proprio qualcuno che lo battesse sulla sua pista.",
            "Valha-me Santa Maria!, alguém realmente devia vencê-lo na pista dele.",
        }),
        (263, new[]
        {
            "Yeah, sure whatever, you're the twelfth racer to lay this on me... I didn't believe the first eleven so why should I believe you?",
            "C'est ça oui... T'es le douzième pilote à venir me dire ça... J'ai pas cru les onze premiers, alors pourquoi que j'te croirais ?",
            "Ja, genau... du bist schon der zwölfte Rennfahrer, der mir das erzählt... Den ersten elf hab' ich's nicht geglaubt, warum sollte ich es dir glauben?",
            "Sí, claro, lo que tú digas, eres el duodécimo piloto que me viene con lo mismo... No creí a los once primeros, ¿por qué iba a creerte a ti?",
            "Ah si, certo... lei è il dodicesimo pilota che me lo dice... Non ho creduto ai primi undici, perché dovrei credere a lei?",
            "É isso, sei... você é o décimo segundo piloto a vir me dizer isso... Não acreditei nos onze primeiros, por que acreditaria em você?",
        }),
        (265, new[]
        {
            "You have to be crazy to dig for gazogem in your own garden. Me, I think it all comes out of Roger's refinery, and a spill on the dock is all anyone's found. What are you gonna do?, at least it's good for business.",
            "Faut être fou pour creuser son jardin à la recherche du gazogem. Moi j'suis sûr que tout ça sort de la raffinerie à Roger, et une fuite sur le quai, c'est tout ce qu'on a trouvé. Qu'est-ce que vous voulez, au moins ça fait marcher le commerce.",
            "Man muß schon verrückt sein, im eigenen Garten nach GazoGem zu graben. Ich glaube ja, das kommt alles aus Holgers Raffinerie, und gefunden hat bisher keiner mehr als eine Pfütze am Hafen. Was soll's, wenigstens belebt's das Geschäft.",
            "Hay que estar loco para buscar gazogem en su propio jardín. Yo creo que todo sale de la refinería de Roger, y lo único que ha encontrado la gente es un derrame en el muelle. ¿Qué se le va a hacer? Por lo menos da vida al comercio.",
            "Bisogna essere pazzi per cercare il gazogem nel proprio giardino. Io credo che venga tutto dalla raffineria di Roger, e l'unica cosa che hanno trovato è una perdita sul molo. Che ci vuole fare?, almeno fa bene agli affari.",
            "Só sendo louco para cavar atrás de gasógeno no próprio jardim. Eu acho que tudo sai da refinaria do Roger, e um vazamento no cais é tudo o que alguém achou. Fazer o quê?, pelo menos isso incentiva o comércio.",
        }),
        (270, new[]
        {
            "Yeah it's pretty serious, this here Cup!! A Franco better win it, this er...fragment of ours. 'Cause no fragment, no ceremony, and no party!! Bah, I don't give a hoot, I've got myself a vineyard... Come on, mister, just a snort before the race?",
            "Haaaaa, ben c'est que c'est grave s'te Coupe !! Faut ben qu'un Knarta la gagne, heu l' fragment à nous. Passe que pas de fragment, pas de cérémonie, et pas de fête !! Baaah, moi j'm'en fiche, j'ai ma Bellevigne... Allez m'sieur, un chtit godet avant la course ?",
            "Oooh ja, das iss ja numal was ganz Ernstes, dieser Pokal!! Ein Bifide muß den gewinnen, äh... unser Fragment da. Weil ohne Fragment keine Zeremonie, und ohne Zeremonie kein Fest!! Bah, is' mir doch alles egal, ich hab' schließlich meine Schönrebe... Naaaa, mein Herr, wie wär's mit'm Gläschen vor dem Rennen?",
            "Haaaaa, ¡¡pues sí que es seria la Copa esa!! Más vale que la gane un purlón, este... el fragmento nuestro. ¡¡Porque sin fragmento, ná de ceremonia y ná de fiesta!! Bahhh, a mí me importa un pito, tengo mi Bellaviña... Venga, señor, ¿un chupito antes de la carrera?",
            "Behhh, è proprio una cosa seria, 'sta Coppa!! Deve vincerla un Knartas, questo ehm... frammento nostro. Sennò niente frammento, niente cerimonia, e niente festa!! Uuf, io me ne infischio, ho la mia Bellavigna... Allora mister, un bicchierino prima della corsa?",
            "Haaaa, é mesmo um negócio sério essa Taça!! Um Knarta tem que ganhar, né, esse nosso... fragmento. Porque sem fragmento, não tem cerimônia, e daí não tem festa!! Baaah, não estou nem aí, tenho o meu vinhedo... E aí, moço, um copinho antes da corrida?",
        }),
        (275, new[]
        {
            "I'm certain there's gazogem buried here. Obviously, must be under the grass. I mean the burgermaster couldn't have found all his under the rock, am I right?",
            "Je suis sûr qu'il y a du gazogem enterré ici. Il est forcément sous l'herbe. Le bourgmestre n'a pas pu trouver tout le sien sous le rocher tout de même, pas vrai ?",
            "Ich bin mir sicher, daß hier GazoGem vergraben ist. Es muß unter dem Gras sein. Schließlich kann der Bürgermeister nicht alles unter dem Fels gefunden haben, oder?",
            "Estoy seguro de que aquí hay gazogem enterrado. Seguro que está bajo la hierba. Vamos, el burgomaestre no pudo encontrar todo el suyo bajo la roca, ¿a que no?",
            "Sono sicuro che qui c'è del gazogem sepolto. Per forza, deve essere sotto l'erba. Il borgomastro non l'avrà mica trovato tutto sotto la roccia, no?",
            "Tenho certeza de que tem gasógeno enterrado aqui. É óbvio, deve estar debaixo da grama. Quer dizer, o prefeito não pode ter achado todo o dele debaixo do rochedo, não é?",
        }),
        (280, new[]
        {
            "I, well, er, well I dig here because it's just as good as somewhere else. Everybody here digs since that masked man paid cash for gazogem, why not me? Heh? And why not here?",
            "Moi euh, ben euh, je creuse ici passe que c'est pas plus mal qu'ailleurs. Tout le monde y creuse depuis que l'homme masqué a payé son gazogem comptant, alors pourquoi pas moi ? Hein ? Et pourquoi pas ici ?",
            "Ich... also... äh, ich grabe hier, weil's hier genauso gut ist wie anderswo. Seit dieser Maskierte GazoGem bar bezahlt hat, graben hier alle, warum nicht auch ich? Hm? Und warum nicht hier?",
            "Ehhh, pues bueno, yo cavo aquí porque es igual aquí que en otra parte. Todo quisque cava desde que ese enmascarado pagó el gazogem al contado, ¿por qué no voy a cavar yo? ¿Eh? ¿Y por qué no aquí?",
            "Io, beh, ehm, beh io scavo qui perché mi pare che vada bene come altrove. Qui scavano tutti da quando quell'uomo mascherato ha pagato il gazogem in contanti, perché non io? Eh? E perché non qui?",
            "Eu, eeé, cavo aqui porque é um lugar tão bom quanto outro qualquer. Todo mundo aqui cava desde que aquele homem mascarado pagou à vista pelo gasógeno, então por que não eu? Hã? E por que não aqui?",
        }),
        (285, new[]
        {
            "This Roger de la Fontaine, he drives his tanker pretty close to the gas. Could well be where he gets it, the good gazogem!!",
            "Le Roger de la Fontaine, il passe bien près du gaz avec sa citerne. Ça pourrait bien être là qu'il le trouve, le bon gazogem !!",
            "Dieser Holger Brunnenschein fährt mit seinem Tanker ganz nah an die Gaswolke ran. Vielleicht holt er sich dort das gute GazoGem!!",
            "El Roger de la Fontaine conduce su cisterna muy cerca del gas. ¡¡Igual es allí donde lo saca, el gazogem bueno!!",
            "Quel Roger de la Fontaine porta la sua cisterna molto vicino al gas. Potrebbe proprio essere là che lo prende, il gazogem buono!!",
            "Esse Roger de la Fontaine, ele leva o navio-tanque dele bem perto do gás. Deve ser lá que ele consegue o gasógeno, o bom!!",
        }),
        (295, new[]
        {
            "Because of this gazogem nonsense, everyone is out digging. So they leave their little rug rats with me all day long. They just don't stop bawling... unless I push them round the race track in the pram.",
            "Avec cette histoire de gazogem, tout le monde est parti creuser. Résultat, ils me refilent leurs marmots toute la journée. Ils arrêtent pas de brailler... sauf quand je les promène en landau autour du circuit.",
            "Wegen diesem GazoGem-Unsinn sind alle draußen am Graben. Und mir bringen sie den ganzen lieben langen Tag ihre Gören vorbei. Die hören einfach nicht auf zu brüllen... außer, ich schiebe sie im Kinderwagen um die Rennstrecke.",
            "Con esa historia del gazogem, todo el mundo se dedica a cavar. Resultado: me endilgan a los chiquillos todo el día. No paran de berrear... salvo cuando les doy una vuelta al circuito en el cochecito.",
            "Con questa storia del gazogem, sono tutti fuori a scavare. Risultato, mi lasciano i loro marmocchi tutto il giorno. Non fanno altro che sbraitare... a meno che non li porti in carrozzina intorno alla pista.",
            "Com essa história de gasógeno, todo mundo saiu para cavar. Resultado, as crianças ficam comigo o dia inteiro. Não param de berrar... a não ser que eu as empurre no carrinho em volta da pista de corrida.",
        }),
        (300, new[]
        {
            "I won't talk!! My parents put me here to punish me 'cause I took nurse's pram round the race track. It wasn't my fault, that pram's faster than it looks. And it's not a loser like you who is going to win the race!!",
            "Ch'parle plus !! Mes parents y m'ont mis ici pour me punir passe que j'ai fait le tour du circuit avec le landau de la nounou. C'est pas ma faute, il est plus rapide qu'il en a l'air, ce landau. Et c'est pas un nul comme toi qui va gagner la course !!",
            "Ich sag' nichts! Ich steh' nur zur Strafe hier, weil ich mit dem Kinderwagen der Kinderfrau um die Rennstrecke gefahren bin. Dafür kann ich nichts, der Kinderwagen ist schneller, als er aussieht. Und so ein Verlierer wie du gewinnt das Rennen sowieso nicht!!",
            "¡¡Chitón!! Mis padres me han dejado aquí para castigarme porque di una vuelta al circuito con el cochecito de la niñera. No fue culpa mía, ese cochecito es más rápido de lo que parece. ¡¡Y no va a ser un pringado como tú quien gane la carrera!!",
            "Non parlo, uffa!! I miei genitori mi hanno messo qui per punizione perché ho fatto il giro della pista con la carrozzina della balia. Non è colpa mia, quella carrozzina è più veloce di quanto sembri. E non è certo un perdente come te che vincerà la corsa!!",
            "Não vou falar!! Meus pais me colocaram aqui de castigo porque eu dei uma volta na pista com o carrinho da babá. Não foi culpa minha, aquele carrinho é mais rápido do que parece. E não é um perdedor como você que vai ganhar a corrida!!",
        }),
        (305, new[]
        {
            "Taking the size of the island, its geological structure and wind direction into account, I can tell you exactly what is in any drop of gazogem! Unfortunately... I uh, lost my glasses.",
            "Compte tenu de la taille de l'îlot, de sa structure géologique et de la direction du vent, je peux vous dire avec précision ce que contient la moindre goutte de gazogem ! Malheureusement ... euh, j'ai perdu mes lunettes.",
            "Ausgehend von der Größe des Eilands, seiner geologischen Struktur und der Windrichtung, kann ich Ihnen genau sagen, was in jedem Tropfen GazoGem steckt! Aber leider... äh, habe ich meine Brille verloren.",
            "¡Teniendo en cuenta el tamaño del islote, su estructura geológica y la dirección del viento, puedo decirle con precisión qué hay en cualquier gota de gazogem! Desgraciadamente... eh, he perdido las gafas.",
            "Vista la dimensione dell'isolotto, la sua struttura geologica e la direzione del vento, posso dirle esattamente cosa c'è in ogni goccia di gazogem! Purtroppo... ehm, ho perso gli occhiali.",
            "Levando-se em conta o tamanho da ilhota, sua estrutura geológica e a direção do vento, posso dizer exatamente o que tem em qualquer gota de gasógeno! Infelizmente... eu, hã, perdi meus óculos.",
        }),
    };
}
