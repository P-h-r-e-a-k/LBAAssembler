"""The opening film's talk: who, when each line starts (s), and the words in the six languages. Heard over the pictures, never seen spoken.

    python lines.py <NewLines folder>     writes talk/<Language>/<who>/<n>_<n>.txt and the voices' samples for batch_lines.py --root talk
"""
CUES = [('Twinsen', 10.6), ('Zoe', 15.9), ('Twinsen', 22.6), ('Zoe', 27.6), ('Twinsen', 30.0), ('Zoe', 33.4), ('Zoe', 40.6), ('Twinsen', 45.4),
        ('Zoe', 50.2), ('Twinsen', 55.6), ('Zoe', 75.6), ('Twinsen', 78.6), ('Zoe', 84.4), ('Twinsen', 87.0)]
WORDS = dict(
 English=["It's been a quiet year, Zoe. Nothing to save. Nothing to fix.",
  "Nothing to fix? Who do you think has been under your car all year?",
  "They have moved the whole Tavern, just to make room for a start line.",
  "Did anybody tell Tim?", "I think he has noticed.",
  "And Raph never stops! Round and round, since breakfast.",
  "Do you ever miss it, Twinsen? The adventures?", "Sometimes. But I would rather drive there.",
  "Then promise me you will look where you are going.",
  "It's only a shower, Zoe. It will be gone by morning.",
  "Gone by morning, you said.", "I didn't say which morning.",
  "Goodnight, Twinsen.", "Goodnight, Zoe."],
 French=["L'année a été calme, Zoé. Rien à sauver. Rien à réparer.",
  "Rien à réparer ? Et qui a passé l'année sous ta voiture, d'après toi ?",
  "Ils ont déplacé toute la Taverne, juste pour faire de la place à une ligne de départ.",
  "Quelqu'un a prévenu Tim ?", "Je crois qu'il l'a remarqué.",
  "Et Raph n'arrête jamais ! Il tourne en rond depuis le petit-déjeuner.",
  "Ça ne te manque jamais, Twinsen ? Les aventures ?", "Parfois. Mais je préférerais y aller en voiture.",
  "Alors promets-moi de regarder où tu vas.",
  "Ce n'est qu'une averse, Zoé. Au matin, ce sera fini.",
  "Fini au matin, tu disais.", "Je n'ai pas dit quel matin.",
  "Bonne nuit, Twinsen.", "Bonne nuit, Zoé."],
 German=["Es war ein ruhiges Jahr, Zoe. Nichts zu retten. Nichts zu reparieren.",
  "Nichts zu reparieren? Was glaubst du, wer das ganze Jahr unter deinem Auto gelegen hat?",
  "Sie haben die ganze Taverne versetzt, nur um Platz für eine Startlinie zu schaffen.",
  "Hat das jemand Tim gesagt?", "Ich glaube, er hat es gemerkt.",
  "Und Raph hört nie auf! Er dreht seit dem Frühstück seine Runden.",
  "Fehlen sie dir manchmal, Twinsen? Die Abenteuer?", "Manchmal. Aber ich würde lieber mit dem Auto hinfahren.",
  "Dann versprich mir, dass du aufpasst, wo du hinfährst.",
  "Das ist nur ein Schauer, Zoe. Bis zum Morgen ist er vorbei.",
  "Bis zum Morgen vorbei, hast du gesagt.", "Ich habe nicht gesagt, bis zu welchem Morgen.",
  "Gute Nacht, Twinsen.", "Gute Nacht, Zoe."],
 Italian=["È stato un anno tranquillo, Zoe. Niente da salvare. Niente da riparare.",
  "Niente da riparare? E chi credi che sia stato sotto la tua macchina tutto l'anno?",
  "Hanno spostato l'intera Taverna, solo per fare posto a una linea di partenza.",
  "Qualcuno l'ha detto a Tim?", "Credo che se ne sia accorto.",
  "E Raph non si ferma mai! Gira e rigira, da colazione.",
  "Non ti mancano mai, Twinsen? Le avventure?", "A volte. Ma preferirei andarci in macchina.",
  "Allora promettimi che guarderai dove vai.",
  "È solo un acquazzone, Zoe. Passerà entro mattina.",
  "Passerà entro mattina, dicevi.", "Non ho detto quale mattina.",
  "Buonanotte, Twinsen.", "Buonanotte, Zoe."],
 Spanish=["Ha sido un año tranquilo, Zoe. Nada que salvar. Nada que arreglar.",
  "¿Nada que arreglar? ¿Y quién crees que ha estado debajo de tu coche todo el año?",
  "Han movido la Taberna entera, solo para hacer sitio a una línea de salida.",
  "¿Se lo ha dicho alguien a Tim?", "Creo que se ha dado cuenta.",
  "¡Y Raph no para nunca! Vueltas y más vueltas, desde el desayuno.",
  "¿No las echas de menos, Twinsen? ¿Las aventuras?", "A veces. Pero preferiría ir en coche.",
  "Entonces prométeme que mirarás por dónde vas.",
  "Solo es un chaparrón, Zoe. Por la mañana habrá pasado.",
  "Por la mañana habrá pasado, decías.", "Yo no dije qué mañana.",
  "Buenas noches, Twinsen.", "Buenas noches, Zoe."],
 Portuguese=["Foi um ano calmo, Zoe. Nada para salvar. Nada para arranjar.",
  "Nada para arranjar? E quem achas que esteve debaixo do teu carro o ano inteiro?",
  "Mudaram a Taberna inteira de sítio, só para dar lugar a uma linha de partida.",
  "Alguém avisou o Tim?", "Acho que ele reparou.",
  "E o Raph nunca para! Às voltas e mais voltas, desde o pequeno-almoço.",
  "Nunca tens saudades, Twinsen? Das aventuras?", "Às vezes. Mas preferia ir de carro.",
  "Então promete-me que olhas por onde vais.",
  "É só um aguaceiro, Zoe. De manhã já passou.",
  "De manhã já passou, disseste tu.", "Eu não disse em que manhã.",
  "Boa noite, Twinsen.", "Boa noite, Zoe."])
def lines(lang): return [(who, t, words) for (who, t), words in zip(CUES, WORDS[lang])]
if __name__ == '__main__':
    import os, shutil, sys
    for lang, words in WORDS.items():
        assert len(words) == len(CUES), lang
        for i, (who, t, w) in enumerate(lines(lang), 1):
            d = f'talk/{lang}/{who}'; os.makedirs(d, exist_ok=True)
            if not os.path.exists(d + '/sample.wav'): shutil.copyfile(f'{sys.argv[1]}/{lang}/{who}/sample.wav', d + '/sample.wav')
            open(f'{d}/{i:03d}_{i:03d}.txt', 'w', encoding='utf-8', newline='').write(w)
