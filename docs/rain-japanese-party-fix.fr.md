# Joueurs japonais absents du DPS - 27 octobre 2026

La capture locale `artifacts/rain-probe-0.41.24/RainDamage-20261027-095803.jsonl`
montre quatre acteurs humains actifs, avec des indices de coups pour chacun.
Les noms des acteurs natifs 1 et 2 utilisent CP932 : `82D082C882C182BF`
et `8E588CE8`. Le lecteur de noms UTF-8 strict rejetait ces noms.
`RainPartyReader` renvoyait alors un membre absent, puis le sampler effacait
l'auteur des coups correspondants. Leurs pertes de PV restaient dans Unassigned.

La version 0.41.25 accepte CP932 apres echec du decodage UTF-8 et conserve
un acteur valide avec un nom de remplacement si son nom reste illisible.
Les controles d'identite et de classification humain/compagnon sont conserves.
Cette correction ne supprime pas les autres limites des coups simultanes
ou des compteurs figes/satures.

Validation : 126 tests memoire reussis, dont les noms reellement captures,
leur equivalent UTF-8 et les noms invalides. Publication Windows x86 reussie
dans `artifacts/rain-0.41.25`. La sonde corrigee `--roster-check` a confirme
les quatre membres humains en jeu ; resultat conserve dans
`artifacts/rain-0.41.25-roster-check.log`.

Apres confirmation de l'utilisateur qu'il est hors combat, la version 0.41.25
a ete activee et le raccourci du Bureau mis a jour. L'ancien processus 0.41.24
a ete remplace. Le journal confirme `Loaded MHF-Z Overlay v0.41.25` et la tache
de lancement utilise `Highest`. Le roster corrige a ete valide en lecture du jeu ;
l'affichage des degats par joueur pendant le prochain combat reste a confirmer.

Consigne utilisateur : ne jamais declencher une demande administrateur
pendant un combat. Preparer les outils et mises a jour sans elevation ;
attendre que l'utilisateur soit hors combat avant toute activation necessitant UAC.

## Carres dans la legende - 0.41.26

La police Skia par defaut est Segoe UI et ne contient pas les glyphes japonais
des pseudos captures. La peinture de la legende DPS demande maintenant a Skia
une police couvrant le japonais (`MatchCharacter(0x3072)`). Sur cette machine,
le moteur selectionne Yu Gothic UI. Une verification avec `ContainsGlyphs`
et un rendu PNG confirme que les deux pseudos, les noms latins et les valeurs
du DPS s'affichent sans glyphes manquants. L'apercu est conserve dans
`artifacts/graph-font-check/font-preview.png`.

Apres confirmation que le jeu est ferme, la version 0.41.26 a ete activee
et le raccourci du Bureau pointe vers son executable avec les droits Highest.
