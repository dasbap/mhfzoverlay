# Attribution Rain depuis un seul client — 25 octobre 2026

## Répercussions tonfa dans le DoT équipe — 0.41.24, 26 octobre

Demande explicite : classer les répercussions de l'ultime tonfa dans DoT.
Cette catégorie décrit ici un effet d'équipe, sans affirmer un auteur humain.
Les quelque 2 000 dégâts signalés ne sont pas reclassés rétroactivement sans
preuve. Le calcul ne crée aucun dégât : il catégorise une perte de PV observée.

Le chemin natif `10871950` consomme les cumuls `+CF2`, incrémente les octets
`+D2A` et appelle `10870060`, qui efface le descripteur `+8C8`. Les tables
du moteur `+E77DCE0` → `+2C` / `+30` donnent la correspondance des parties et
les coefficients. Le maximum `+6BC` est décodé avec les clés natives.
Pour chaque partie consommée, le montant brut est le produit float32 du
maximum et du coefficient, tronqué ; il est distribué dans `+854` selon la
table. Chaque contribution physique est ensuite multipliée par la défense,
tronquée séparément et portée au minimum à un, comme dans le jeu.

La reconnaissance exige : compteur d'explosion avançant d'une unité,
cumuls correspondants passant de positif à zéro, paramètres stables et
perte de PV exactement égale à la somme attendue. Une consommation peut
précéder la baisse de PV de 100 ms au maximum. Les dégâts ordinaires déjà
en attente, les canaux annexes `+D80` → `+4E`, le canal `+D54`, un descripteur
actif, un mélange, un changement d'entité ou une interruption de lecture
empêchent la confirmation. Ces pertes restent alors Unassigned.

Validation : 120 tests mémoire réussis, dont consommation retardée, arrondis
par partie, mélange, rupture de lecture, paramètres modifiés et conservation
du total avec compteurs joueurs saturés. Ces tests ne constituent pas encore
une validation complète en jeu. Le relevé court `RainDamage-20261026-175028`
ne contenait pas de nouvelle explosion observable.

Piste pour l'auteur réel, encore indépendante de cette catégorisation : le
descripteur de sous-type `+6E == 111` déclenche `108BBEC6` → `1086FE90` →
`1086FD50`, puis le délai `+D16` et le masque `+D34`. Deux séquences de
l'ancien relevé `RainDamage-20261025-184626` montrent ce déclenchement puis
la consommation environ 1,7 seconde après. Diagnostic conservé dans
`artifacts/tonfa-trigger-owner-research.json`. Aucune attribution individuelle
nouvelle n'est appliquée sur cette seule piste ; l'émetteur réseau reste
distinct de l'auteur du coup.

Le DPS multijoueur complet n'est pas validé. Le diagnostic ajouté à
`tools/RainDamageProbe` lit le seul client local, avec les droits `0x410`.
Il n'injecte rien, n'écrit rien dans le jeu et ne remet aucun compteur à zéro.
L'overlay 0.41.12 et les modifications préexistantes sont conservés.

## Relevé en cours

Capture : `artifacts/rain-combat-probe-v2/RainDamage-20261025-170159.jsonl`.
Le premier relevé, commencé en ville, reste dans `artifacts/rain-combat-probe`.
Les heures ci-dessous sont UTC, issues du journal ou de la réception des messages.
Les annonces utilisateur ne sont pas des frontières de coups précises.

- Entrée en quête 23527 : 17:02:23.993636, acteur local natif 0.
- Cette session place ads19360 en acteur 0 et nymy en acteur 1. Ce placement est
  différent de la capture Meraginasu précédente ; ne pas fixer ces indices en dur.
- Première rencontre : monstre 94, frappes simultanées confirmées par l'utilisateur.
  Des baisses périodiques de 54 THP apparaissent aussi sans progression des
  compteurs : leur source ne doit pas être déduite du dernier descripteur.
  Leur cause précise reste à établir.
- À partir de l'annonce reçue à 17:07:31 : phase ads19360 seul sur Kut-Ku bleu,
  monstre 38. Les quinze premières baisses observées entre 17:08:02 et 17:08:28
  pointent vers l'acteur 0 et seul son compteur progresse. Cela valide cette
  comparaison limitée, pas les cas après mort, changement d'autorité ou saturation.
- La phase annoncée « Nymy seul » à 17:10:44 a ensuite été corrigée par
  l'utilisateur : il frappait aussi. Elle est donc mixte et ne constitue pas
  une validation séparée de Nymy. Les deux pertes de 398 THP associées au joueur
  local ne doivent pas être présentées comme des coups Reflect confirmés.
- À 17:20:21, l'utilisateur annonce qu'il va mourir. L'heure effective et les
  reprises de frappes doivent encore être marquées.

Relevé enrichi en cours :
`artifacts/rain-combat-probe-v3/RainDamage-20261025-171923.jsonl`.
Il ajoute le contexte jusqu'à `+29FF`, les descripteurs jusqu'à `+17F`, la zone
de travail des attaques, les statistiques de collision et le compteur personnel.
Le champ contexte `+2888` décrit une autorité de session candidate d'après le
code étudié ; il ne doit pas être traité comme l'auteur des coups ni comme une
preuve d'autorité individuelle sur chaque monstre.

## Après la mort et correction 0.41.13

Mort annoncée à 17:21:56. Dans le relevé qui suit, les compteurs restent à
`0 / 4637 / 0 / 0` alors que les PV baissent. Le descripteur devient nul, puis
peut de nouveau pointer vers un acteur sans progression de compteur. Le champ
d'autorité de session candidat reste à 0 : ce relevé ne prouve donc pas une
migration de l'hôte de session. Les indices natifs restent 0 et 1.

L'utilisateur signale après son retour des nombres d'environ 1100 attribués
aux joueurs, jugés incohérents avec la barre de PV. Aucune remontée des PV n'a
été observée dans cette capture lors du contrôle : ne pas présenter une
correction de PV à la hausse comme la cause démontrée. Les pertes observées
peuvent regrouper plusieurs coups et le dernier descripteur ne suffit pas à
en attribuer la totalité.

La 0.41.13 exige donc, en présence d'autres humains, une progression récente du
compteur de l'acteur candidat, en plus des contrôles de source déjà présents.
Une progression ne peut confirmer qu'une seule perte observée. Les contributions
récentes de plusieurs acteurs, les sources anciennes et les compteurs figés ou
saturés sans preuve nouvelle laissent la perte dans Unassigned. Ce garde-fou ne
constitue pas une preuve parfaite de source et n'achève pas le DPS multijoueur.
Les nombres issus des observations portent désormais le marqueur ≈.

Les comportements solo, compagnons et Reflect déjà testés sont conservés.
En multijoueur humain, la priorité à l'absence d'attribution trompeuse réduit
l'attribution individuelle après saturation ; les pertes de PV continuent à
s'accumuler dans Unassigned. Il faut encore une source indépendante fiable pour
retrouver un DPS individuel complet dans ces cas.

Validation : 62 tests mémoire et 5 tests des analyseurs réussis ; publication
Windows x86 réussie dans `artifacts/rain-0.41.13`. Rejeu d'une portion de la
capture v3 : ancien et nouveau calcul donnent tous deux 45 955 THP au total,
dont respectivement 4 179 et 17 114 THP Unassigned. Les 12 935 THP reclassés
ne sont pas supprimés. Le journal actif peut produire d'autres totaux lors d'un
rejeu ultérieur. La validation en jeu de la 0.41.13 reste à faire.

La 0.41.13 a ensuite été lancée (journal : 17:34:24 UTC). L'utilisateur confirme
que, mort définitivement, il voit les dégâts de Nymy passer dans Unassigned.
C'est la limite conservatrice attendue, pas une résolution de l'attribution.
Annonce de mort définitive reçue à 17:38:14 UTC. Les pertes suivantes présentent
des périodes sans descripteur d'acteur ni dégâts de parties en attente dans les
cinq dernières lectures. Aucun auteur certain n'en est déduit.

La capture v3 se termine normalement à 17:43:11.7738643 UTC après 90 000
itérations. Rejeu final : total 85 555 THP dans les deux calculateurs ; ancien
Unassigned 19 043 THP, conservateur 38 760 THP. Le résultat est conservé dans
`artifacts/rain-combat-probe-v3/replay-comparison.json`.

## Lisibilité du graphique 0.41.14

À la demande de l'utilisateur, l'axe vertical a des graduations de 14 points,
une grille contrastée, une origine à zéro et le libellé DPS (THP/s) pour Rain.
La légende indique aussi la valeur courante à côté de chaque nom et d'Unassigned.
Le graphique a un fond sombre et une taille minimale de 400 × 240 pour conserver
de la place aux graduations et aux légendes. Cette modification ne change pas
le calcul ni le degré de confiance de l'attribution.

Publication x86 et analyse XML du XAML réussies. La validation visuelle par
l'utilisateur reste à faire ; aucune capture d'écran globale n'a été effectuée.

## Test tonfas et correction de l'ordre des indices — 0.41.15

Nouvelle observation :
`artifacts/rain-combat-probe-v3/RainDamage-20261025-174843.jsonl`.
Phase annoncée « tonfas, moi seul » reçue à 17:51:56 UTC. L'utilisateur précise
que l'élément est glace ; les pertes périodiques ne sont donc pas déclarées comme
du poison sur la seule base de leur cadence. Des pertes régulières de 6, 15 puis
22 THP sont observées sans progression du compteur ; leur source reste à établir.

Le relevé révèle aussi une perte d'attribution causée par le garde-fou 0.41.13/14 :
à 17:52:09.986 le compteur local passe à 36 sans perte de PV ; à 17:52:10.016
il passe à 85 pendant la première perte de 18 PV ; à 17:52:10.047 survient
la seconde perte de 24 PV, sans nouvelle progression. Mémoriser seulement le
dernier indice consommait l'indice 85 pour la première perte puis rejetait la
seconde, malgré l'indice 36 antérieur disponible.

La 0.41.15 conserve les progressions observées dans une file par acteur et
les consomme dans leur ordre. Le délai de validité reste de 60 ms et les rejets
de sources manquantes, de contributions mélangées et de compteurs figés sont
maintenus. Une progression n'est toujours consommée qu'une fois.

Validation : 63 tests mémoire réussis. Sur la portion exportée
`tonfa-solo-175156-frames.jsonl` (7100 frames), le total reste 16 891 THP :
le garde-fou précédent attribue 11 784 THP au joueur et laisse 5107 THP inconnus ;
la file ordonnée attribue 12 675 THP et laisse 4216 THP inconnus. Les 891 THP
récupérés ne constituent pas une validation de toutes les autres pertes.
La validation en jeu de la 0.41.15 reste nécessaire.

Fin de quête annoncée à 17:58:09 UTC. Retour en ville confirmé par quête zéro
et liste de monstres vide. Sonde arrêtée à 17:59:59 UTC ; aucune sonde laissée
active pour la pause. Le fichier arrêté peut avoir une dernière ligne partielle,
ignorée par les analyseurs ; les 42 750 frames complètes sont conservées.

Résultat final de cette capture : total de 35 120 THP dans les deux variantes.
La 0.41.13/14 laisse 10 277 THP dans Unassigned ; la file ordonnée laisse 8415 THP,
soit 1862 THP supplémentaires attribués sur l'ensemble du relevé. La comparaison
du total ne prouve pas à elle seule la justesse de chaque attribution.

La 0.41.15 est compilée dans `artifacts/rain-0.41.15`, prête pour le prochain
test en jeu ; elle n'a pas remplacé la 0.41.14 pendant la pause. La sonde mise
à jour est publiée dans `artifacts/rain-probe-0.41.15` et reste arrêtée. Les
compilations ont réussi, ainsi que 63 tests mémoire et 5 tests des analyseurs.
Les modifications initialement non commitées sont conservées ; aucun commit ni
envoi sur GitHub n'a été effectué dans cette session.

Pour la reprise : valider la lisibilité du graphique, les coups rapides aux
tonfas avec la 0.41.15 et continuer à chercher une preuve de source indépendante
des compteurs en cas de mort, autorité distante et saturation. L'alerte Zenith
reste à terminer après explication de l'écart de résistances distantes.

## Chemins supplémentaires examinés

La DLL de référence locale sert à interpréter le code ; chaque hypothèse doit
être confirmée sur Rain. Adresses virtuelles pour base de référence `0x10000000`.

- `114E1730` : les catégories 1..4 vont à `10900F20` avec l'acteur 0..3 ;
  les catégories 11..14 utilisent les acteurs 4..7. La catégorie 8 va à
  `10902DC0`, la catégorie 10 à `109056C0`. L'émetteur de transport ne remplace
  jamais l'auteur d'un coup.
- `10900F20` conserve des états joueur et des champs annexes. `10A7E850`
  résout les structures annexes à `moteur+E2A32F0+acteur*9D0`. Elles sont
  maintenant capturées avec les PV et les files réseau.
- `108AF6D0..108AF6F7` : pour le type de descripteur 9, le bit `8000` du mot
  `+96` peut fournir un acteur via `&3` si l'argument attaquant est nul. Les
  premières observations ne présentent pas ce marqueur. Il n'est pas utilisé
  pour attribuer des dégâts dans l'overlay.
- `114E29E5` consomme une longueur de sous-message sur un octet. La taille de
  l'enveloppe est sur quatre octets. `114E29A9` saute quatre octets supplémentaires
  lorsque le demi-octet haut des flags est non nul.
- L'ancien `.tools/analyze-network-queues.py` parcourait les capacités entières,
  incluant des données déjà consommées. Le nouvel analyseur utilise les
  descripteurs de file (longueur, capacité, pointeur). Ses observations ne prouvent
  pas l'exhaustivité du trafic reçu entre deux lectures.

## Reprise solo : Ice Age et cumuls tonfa, 0.41.16

Le joueur confirme Ice Age. Sur Tigrex, il observe 19 puis 8 PV perdus sans
frapper. Le champ monstre `+D54` contient un accumulateur brut différé :
31 à défense 0,639 donne 19 THP ; 13 donne 8 THP. Les autres relevés donnent
13 × 0,5 → 6, 31 × 0,55 → 17 et 44 × 0,55 → 24.
La routine `10841DB0` consomme cet accumulateur, applique la défense et
tronque avec un minimum de 1. Le chemin `101C30B0` appelle son alimentation
`10841D40`. `101C2C20` résout l'état Ice Age au champ `+554` de la structure
annexe `moteur+E2A32F0+acteur*9D0`, sous contrôle du talent 504.

La lecture de source vérifie les huit emplacements natifs, le cache de talent,
l'unicité du porteur, son effet actif, son propriétaire et sa zone. Une lecture
ambiguë reste inconnue. L'attribution exige une consommation observée en moins
de 100 ms avec une baisse de PV exactement égale au montant calculé et une
défense stable. Un diagnostic en direct a confirmé trois consommations ;
la validation de ce chemin dans l'overlay et en multijoueur reste nécessaire.

Signaux de consommation des cumuls : 18:49:19 et 18:50:07 UTC, 25 octobre 2026.
À 18:50:10.0960894 UTC, la capture observe 4283 → 4011 PV (272 THP), sans
descripteur ni progression du compteur 8895. Le chemin `10871D20` →
`10871950` → `10870060` consomme les cumuls ; `10870060` efface explicitement
le descripteur `+8C8`. Aucun auteur fiable n'est établi dans ce chemin.
Le signal du joueur et les anciens octets de propriétaire de partie ne servent
pas de preuve : ces dégâts restent Unassigned. Cela n'épuise pas les autres
sources possibles sur le client.

La 0.41.16 ajoute aussi les nombres flottants gris « Unassigned ≈ ».
Compilation réussie dans `artifacts/rain-0.41.16`, 80 tests mémoire et 5 tests
d'analyse réussis. Le lancement et la validation visuelle restent à confirmer.
Le rejeu corrigé limite la Road au monstre de l'emplacement zéro, comme le
sampler réel ; les anciens totaux de rejeu pouvaient inclure de petits monstres.
Les captures anciennes sans métadonnées IceAge ne valident pas ce nouveau chemin.

## Ravi : absence de tous les nombres, 0.41.17

Après lancement confirmé de la 0.41.16, l'utilisateur signale qu'aucun nombre
de dégâts ne s'affiche sur le Ravi (quête 54751). Les nombres sont activés
dans les réglages effectifs. Lecture en direct : état de quête 0, temps initial
`moteur+2AFA820 = 0`, temps courant `moteur+E7FE170 = 44710`. Le calcul du
temps écoulé renvoie donc zéro, et l'ancien retour anticipé empêchait même
`RainHealthDamageSampler.Configure` d'être appelé.

La 0.41.17 configure le suivi avant de vérifier le dénominateur DPS. Les
nombres et le cumul des pertes de PV peuvent ainsi fonctionner indépendamment
du chronomètre. Aucun temps de départ ni DPS de quête n'est inventé lorsque
ce champ reste absent. Les échantillons de la sonde voient bien le monstre
149, une défense de 0,04 et des compteurs nuls ; cela ne prouve pas une source.
Le relevé actif a été renouvelé avec les métadonnées IceAge dans
`artifacts/rain-probe-0.41.16-final/RainDamage-20261025-190401.jsonl`.
La validation visuelle de la correction reste nécessaire.

## Quêtes sans temps initial : départ au premier dégât, 0.41.18

À la demande du joueur, lorsque le temps initial manque, le DPS utilise le
temps monotone depuis la première baisse de PV acceptée par le tracker.
La date retenue est celle de l'observation, avant les 30 ms de confirmation.
Unassigned déclenche aussi ce départ commun à tous les joueurs. Les valeurs
de référence initiales et les décodages transitoires rejetés ne le déclenchent
pas. Le départ reste fixé pendant les morts et changements de monstre ; un
nettoyage de quête le réinitialise. Si l'overlay commence au milieu du combat,
il utilise seulement les dégâts et le début qu'il a observés.

Le DPS local et les courbes de groupe utilisent cette même origine. Un temps
de quête valide conserve le calcul existant. Le statut affiche « since first
observed damage » en l'absence de temps initial. Les quatre tests ajoutés
portent le total à 84 tests mémoire réussis. Les versions 0.41.17 puis 0.41.18
ont été lancées ; le journal de la 0.41.18 confirme son chargement. Le relevé
continue. La validation visuelle des nombres et du nouveau départ reste à obtenir.

## Ravi : table d'espèces vide et synchronisations, 0.41.19

Le temps seul n'expliquait pas l'absence des nombres. Lecture simultanée sur
la quête 54751 : les quatre octets `moteur+1BEF3D9` sont tous nuls, tandis que
la recherche d'entité chargée retourne le monstre 149 avec des baisses de PV.
Le sampler ignorait donc les quatre emplacements. La 0.41.19 lit les espèces
des entités validées, aussi hors Road, pour le suivi et les gardes d'affichage
des PV. Cinq tests ajoutés : quatre emplacements et rejet d'un acteur joueur.
Les 89 tests mémoire passent. La compilation réussit et le journal confirme
le lancement de la 0.41.19 (PID 2488 au moment du démarrage).

Après lancement, l'utilisateur signale des chiffres bizarres, sans préciser
encore leur emplacement. Les paramètres effectifs utilisent les nombres bruts
(`Automatic`, EHP désactivé). Le relevé observe notamment, le 25 octobre 2026
à 19:30:43.279 UTC, 14951 → 13298 PV (1653 THP), puis à 19:31:00.631 UTC,
13298 → 12220 (1078 THP), puis à 19:31:21.487 UTC, 12220 → 11320 (900 THP).
Descripteur nul, quatre compteurs nuls, défense 0,04. Ces observations peuvent
être des lots synchronisés ; elles ne prouvent ni un coup individuel, ni un
joueur source, ni la cause précise du signalement visuel. Unassigned reste
nécessaire. Ne pas corriger ces valeurs par une division arbitraire.

## Ravi : tous les nombres périodiques dans Unassigned

L'utilisateur confirme que tous les dégâts sont Unassigned et périodiques,
puis signale des pertes de 1840. L'analyse bornée du relevé jusqu'à
19:35:23 UTC trouve 6092 → 4252 (1840) à 19:34:23.696 UTC, suivi de
4252 → 3176 (1076), 3176 → 1845 (1331), puis 1845 → 0 (1845).
Le relevé contient une seule baisse exactement égale à 1840 à cette date ;
il ne permet donc pas de conclure à un effet fixe de 1840 par période.

Sur 65233 images de cette quête jusqu'à 19:34:25 UTC, le compteur personnel
`moteur+E8DCF18` vaut d'abord 675, puis zéro après 19:14:31 UTC sans nouvelle
progression. Le compteur de coups `moteur+ECB2DC6` reste nul. Le code de
référence `108B0E00` incrémente bien ce dernier sous contrôle de l'acteur local,
mais cette trace ne fournit aucun coup pendant le relevé Ravi. Rapports :
`artifacts/ravi-client-counters-0.41.19.json`, `ravi-periodic-1840.json`.

L'analyse des files occupées observe d'autres messages, sans preuve de dégâts :
catégorie 10, sous-types 6/2/8 ; messages d'acteurs sous-types 11/12/20/29/31.
`10901AE6` écrit zone et flags ; `10901B20` écrit notamment des champs de vie
du joueur ; `10901C36` copie des états annexes `+8D8..8E2` ; `10901DB6` copie
`+5A0..610`. Aucun de ces chemins examinés ne fournit encore montant et auteur
d'un coup sur le monstre. Le sous-type 31 appelle `101C5B70` avec des acteurs,
sans montant explicite à ce niveau ; sa sémantique reste à approfondir.
Rapport : `artifacts/ravi-network-categories-0.41.19.json`.

Le résultat actuel sur ce Ravi est un suivi des pertes de PV globales, pas
un DPS par joueur ni une suite de coups individuels. Le transport réseau et
les états de compétences ne sont pas convertis en preuves d'attribution.

## Nouveau Ravi phase 3 : sources présentes, puis quatre compteurs saturés

L'utilisateur relance un Ravi et confirme beaucoup de nombres, avec des noms
et Unassigned. Le relevé `artifacts/rain-probe-ravi-phase3/RainDamage-20261025-194159.jsonl`
montre cette fois des descripteurs et les quatre compteurs actifs. À 19:43:02 UTC,
local natif 1, compteurs `[32767,23532,32767,10343]`, temps initial 54000 et
temps courant 51408. Le Ravi précédent avait les quatre compteurs nuls et le
temps initial nul ; ce contraste ne prouve pas sa cause ni un changement d'hôte.
L'indice de session étudié en `contexte+2888` reste 0 pendant ce nouveau combat,
alors que le local vaut 1. Les sources peuvent donc être présentes sans égalité
de ces deux indices. Ne pas appeler cet indice l'autorité du monstre.

À 19:47:07 UTC, les quatre compteurs valent 32767, les PV et le descripteur
continuent à évoluer ; l'utilisateur confirme que tous les nombres sont passés
dans Unassigned. La garde de contribution explique ce basculement. Elle n'est
pas supprimée sans preuve alternative.

Piste supplémentaire : la routine de collision écrit l'acteur dans
`monstre+CDE+partie` à `108BF449`, puis accumule le montant dans `+854+2*partie`
avant la saturation des compteurs de contribution (`108C08BE..108C08F2`).
La consommation `10841DB0` applique défense, troncature et minimum par partie.
Le helper `1004B1D0` ajoute aussi un canal de dégâts via `monstre+D80` → `+4E`
(repli moteur `+E800188`). Ces montants ne doivent pas être ignorés.

Le premier diagnostic retrouve 582 correspondances après saturation avec
montant exact, même acteur candidat et même descripteur. Ce nombre n'est pas
un compte de coups confirmés : il manque encore les contrôles des lectures
et des coups regroupés. La sonde enrichie ajoute le canal annexe et vérifie
sa stabilité. Capture active :
`artifacts/rain-probe-ravi-phase3-extra/RainDamage-20261025-194946.jsonl`.

Rapport borné à 46771332 octets, jusqu'à 19:51:40.430 UTC : 309 consommations
observées, 220 correspondances de montant, 205 candidats avec même source et
descripteur, tous après saturation, avec le canal annexe observé nul.
`artifacts/ravi-phase3-pending-extra-report.json` conserve les détails.
Le nouvel analyseur `tools/RainDamageProbe/analyze_pending_damage.py` permet
de refaire le diagnostic. Il ne modifie aucune attribution dans l'overlay.
Risque restant : des frappes de plusieurs acteurs sur une même partie entre
deux lectures peuvent laisser seulement le dernier propriétaire ; une égalité
de montant ne prouve pas à elle seule l'unicité de l'auteur. Une phase où le
joueur local s'éloigne sans frapper est demandée pour chercher de faux positifs.

La recherche hors ligne ajoute `immediates` à `.tools/EngineAnalysis` et
conserve les branches d'espèce dans `artifacts/ravi-species-branches.txt`.
Le sous-type joueur 31 (`101C5B70`) examiné calcule des distances et applique
des états entre acteurs ; aucun montant de coup sur monstre n'est établi dans
ce chemin. Les nouvelles sondes compilent ; les 5 tests des analyseurs passent.
L'overlay reste en 0.41.19, sans nouvelle règle d'attribution de cette piste.

## Pause après le Ravi phase 3

L'utilisateur ferme l'overlay pour le moment. La sonde enrichie (PID 3676,
chemin vérifié) est arrêtée ; aucun processus RainDamageProbe ne reste actif.
La capture finale fait 129206441 octets. Les informations d'arrêt sont dans
`artifacts/ravi-phase3-capture-stop.json`. Une dernière ligne partielle peut
rester après l'arrêt ; les analyseurs l'ignorent. La phase témoin sans frappe
n'a pas été réalisée : ne pas traiter son annonce comme une validation.
La piste des dégâts en attente reste hors de l'attribution de la 0.41.19.
Captures, rapports et modifications non commitées sont conservés.

## Après relance : courbe revenue, source de nouveau absente

L'overlay 0.41.19 est relancé (PID 21844), détecte la quête 54751. L'utilisateur
voit d'abord le cadre et les noms sans courbes, puis confirme le retour de la
courbe avec seulement Unassigned et des mises à jour irrégulières. Réglages :
graphique activé, temps initial 54000, temps courant 47506, état de quête 0.
La visibilité des courbes revient sans nouveau build ni changement d'attribution.

Lecture ponctuelle ensuite : entité 240373184, local natif 1, indice de session
étudié 0, quatre compteurs nuls, huit montants en attente nuls, descripteur nul.
Deux lectures suivantes ne retrouvent plus l'entité, compatible avec une
transition mais sans preuve de la phase exacte. Ce cas est distinct du plafond
32767 : ne pas attribuer automatiquement tout Unassigned à la saturation.
La piste des dégâts en attente exige que ces informations existent ; elle ne
résout pas les phases où le client ne conserve que les baisses de PV dans les
champs actuellement suivis. Le relevé continu reste arrêté ; ces contrôles sont
des lectures ponctuelles, pas une reprise de capture ni une écriture en jeu.

## Petits dégâts peu visibles sur la courbe : 0.41.20

Le code ne filtre pas les pertes selon un seuil de taille, mais les courbes
jusqu'à la 0.41.19 divisent les cumuls par tout le temps écoulé : 1 THP après
1000 secondes change la moyenne de 0,001 THP/s. La courbe locale dépend aussi
du chemin historique de journalisation, tandis que les autres courbes ont leur
propre publication. Une échelle dominée par de gros pics peut encore masquer
visuellement de très faibles valeurs sur un axe linéaire.

La 0.41.20 publie toutes les courbes Rain sur une même fenêtre récente de
5 secondes : somme des pertes acceptées dans cette fenêtre divisée par cinq.
Une perte isolée de 1 THP donne donc 0,20 THP/s tant qu'elle est dans la fenêtre.
Le statut et l'axe indiquent « last 5 seconds » / « DPS 5s », la légende affiche
deux décimales et des marqueurs de 3 pixels rendent les points plus repérables.
Le DPS moyen et les totaux restent dans les statistiques et l'historique.
La publication historique n'ajoute plus de points de moyenne à la courbe Rain,
et la courbe locale est nettoyée avec les autres entre les quêtes.

`ObservedDamageWindow` conserve cinq canaux, dont Unassigned, sans réattribuer
les pertes. La fenêtre inclut les observations confirmées une fois seulement,
expire les événements à cinq secondes et se vide au nettoyage de quête.
Six tests supplémentaires vérifient les pertes de 1 PV, les sources inconnues,
l'expiration et les resets ; total : 95 tests mémoire réussis. La compilation
réussit et le journal confirme le lancement de la 0.41.20 (PID 24852).
L'utilisateur annonce un nouveau Ravi ; le relevé est repris dans
`artifacts/rain-probe-ravi-phase3-extra/RainDamage-20261025-201228.jsonl`.
La validation visuelle de cette nouvelle courbe reste à obtenir. La piste
d'attribution par dégâts en attente n'est toujours pas activée.

## Reprise du 26 octobre : Overall et DoT d'équipe, 0.41.21

L'utilisateur demande les DoT dans les dégâts d'équipe / Overall, avec pour
objectif final une source pour chaque dégât. Il précise vouloir tout voir :
ne pas faire disparaître Unassigned en masquant ou renommant les inconnus.
L'attribution après saturation reste donc un objectif non atteint.

La 0.41.21 ajoute une courbe Overall et un total cumulatif. Overall vaut la
somme des joueurs, des effets d'équipe confirmés et d'Unassigned, une seule
fois. Ce total décrit les pertes de PV observées ; ce n'est pas une attribution
supplémentaire à un joueur. La fenêtre récente comporte six canaux : quatre
joueurs, source inconnue et effet d'équipe confirmé.

Ice Age confirmé par une consommation exacte du champ D54 est désormais
compté dans TeamEffectDamage et affiché « Team · DoT ≈ », même sans propriétaire
unique. Il ne gonfle pas les totaux individuels. La preuve de montant est
séparée de la preuve de propriétaire. Défense changeante, lecture manquante,
gap et pertes mélangées restent non confirmés ; le simple caractère périodique
ne suffit pas à déclarer un DoT. Aucun autre DoT n'est déclaré reconnu ici.

Sept tests ajoutés, 102 tests mémoire réussis. Le rejeu du Ravi phase 3
`194159` conserve 21621 THP dans les trois variantes : avec Ice Age, joueurs
`[780,782,729,1093]`, effets d'équipe 648, Unassigned 17589. Le total est conservé
sans double comptage. Le rejeu utilise aussi la nouvelle catégorie.

La compilation réussit. Après une première demande UAC annulée, l'utilisateur
autorise explicitement sa réouverture ; le journal confirme ensuite le lancement
de la 0.41.21, PID 18456. Client courant à la reprise : PID 12608. La validation
visuelle en combat reste nécessaire. Aucun nouveau relevé continu n'est lancé
pendant cette reprise ; l'ancien relevé peut être terminé depuis la veille.
Toutes les modifications préexistantes sont conservées, sans commit ni push.

## Nombres de dégâts compacts : 0.41.22

À la demande du joueur, les nombres flottants Rain utilisent les quatre premiers
caractères du pseudo, un espace puis le montant : `ads1 123`, `Nymy 45`.
Le pseudo local vient du membre local lu en mémoire, avec « Vous » comme repli.
La troncature respecte les éléments de texte Unicode. Suppression des signes
≈, du séparateur et des points d'exclamation dans ces nombres ; les catégories
restent visibles comme `Unas 123` et `DoT 6`. Taille 16, contour 2, animation
de grossissement plafonnée à 1,15 au lieu de 1,5. Les couleurs par source restent
présentes et les règles d'attribution ne sont pas modifiées par ce format.
La 0.41.22 compile avec succès ; modification visuelle, sans nouveau test mémoire.

## Road du 26 octobre : confirmation DoT retardée, 0.41.23

L'utilisateur signale encore Unassigned en 0.41.22. Un relevé court de
5000 images est réalisé, puis se termine normalement :
`artifacts/rain-probe-0.41.21/RainDamage-20261026-114958.jsonl`.
Quête 23527, local natif 0 ads19360, natif 1 nymy. Pendant le cas examiné,
les compteurs ne sont pas saturés. Monstre 105, défense 0,46199998.

Séquence témoin UTC : 11:50:15.466, accumulateur D54 = 152, PV 18933 ;
11:50:15.497, PV 18863 mais accumulateur toujours 152 ; 11:50:15.513,
accumulateur nul et PV inchangés. Les 70 THP correspondent au DoT. Le tracker
attendait le passage à zéro, comparait aux PV de la lecture précédente et
manquait donc ce tick quand la baisse précédait la remise à zéro.

La 0.41.23 conserve les PV au début du cycle et la date de la baisse unique.
À réception de la confirmation, elle peut marquer cette observation exacte
comme effet d'équipe tant qu'elle attend encore les 30 ms de confirmation du
tracker HP. Aucun dégât déjà publié n'est retiré ou réattribué. Une preuve
arrivant après publication reste inconnue. Plusieurs baisses pendant le même
cycle, une première lecture trop tardive, un gap ou un changement de défense
restent non confirmés. Ce chemin ne donne pas ces dégâts à un joueur.

Quatre tests ajoutés : 106 tests mémoire réussis. Rejeu des mêmes 5000 images :
total 23817 THP dans les deux versions ; joueurs `[12476,1098,0,0]` inchangés,
Unassigned 7116 → 5801, effets d'équipe 3127 → 4442. Soit 1315 THP récupérés
pour les DoT, sans double comptage. Le rapport est conservé dans
`artifacts/road-dot-delay-0.41.23-replay.json`. La compilation réussit.
Le format compact introduit dans la 0.41.22 est conservé. L'objectif d'une
source pour tous les dégâts demeure non atteint, notamment après saturation.

## Mort en Road et nouveau combat Zenith : observations complémentaires

Après un signalement de mort et de dégâts locaux devenus Unassigned, relevé
court terminé : `artifacts/rain-probe-0.41.23/RainDamage-20261026-120235.jsonl`.
Local natif 0 ads19360 et natif 1 nymy restent stables pendant le relevé.
Monstre 71, étage 9, deux compteurs à 32767. Le relevé ne précède pas la mort :
il confirme la saturation observée ensuite, pas un changement causé par la mort.
L'utilisateur quitte la quête avant de réaliser un contrôle de frappe séparée.

Le compteur natif de coups locaux `ECB2DC6` continue à augmenter (96 hausses).
Le champ legacy `E8DCF18` augmente aussi et se remet naturellement à zéro.
Diagnostic strict montant/temps, sans DoT en attente : 73 correspondances
uniques à ±60 ms, total 2679 THP, malgré la saturation du compteur du monstre.
Rapport `artifacts/road-after-cart-personal-evidence.json`. Cette corrélation
n'est pas promue en attribution : l'origine exacte du champ, les resets,
les changements d'autorité et les dégâts simultanés restent à valider.
L'analyseur hors ligne ajoute le mode `range`, références conservées dans
`artifacts/personal-counter-region-references.txt`. Les références voisines
du bloc CE70 ne prouvent pas à elles seules la sémantique du champ CF18.

Nouveau signalement d'absence de nombres, quête Zenith 23708 « Blasting Arms » :
relevé court terminé `artifacts/rain-probe-0.41.23/RainDamage-20261026-121356.jsonl`.
2000 images, monstre 170, compteur `[32767,22065,9,32]` figé, source de coup
nulle. Trois pertes de PV (109, 520, 472), total 1101 THP, toutes Unassigned.
Le champ legacy CF18 reste à 211 et le compteur de coups à 80 dans ce segment.
Le joueur confirme ensuite qu'il frappe, puis annonce la fin de quête ; cette
réponse n'est pas précisément alignée sur les secondes du relevé terminé.
Ne pas présenter ce champ figé comme des coups nouveaux ou comme une solution
valide pour toutes les quêtes. Aucun nouveau correctif n'est lancé dans cette étape.

Préférence explicite du joueur : il joue et ne peut pas forcément répondre aux
questions. Privilégier les relevés passifs et les contrôles indépendants ; ne pas
enchaîner les demandes de phases de frappe ou de réponses pendant le combat.

## Vérification de la dernière partie sauvegardée (26 octobre, 13 h 38)

À la demande du joueur, contrôle en lecture seule de la base de l'overlay :
dernier RunID 6, quête 23708 « Blasting Arms », sauvegardée à 12:38:44 UTC
(13:38:44 Paris). Entrée de quête journalisée à 13:27:08. Durée enregistrée
11:03.633, dégâts locaux sauvegardés 14346 THP sur 619 entrées, moyenne
recalculée 21,6174 THP/s. La dernière entrée de dégâts arrive au temps final
enregistré ; le suivi local ne s'est pas arrêté avant la fin de cette partie.
Aucun cart dans CartsDictionary, minimum des PV joueur enregistrés 46.
Compteur de coups final 1180 : ce n'est pas un nombre de coups de cette quête
à présenter sans vérifier son reset et sa sémantique.

PV monstre journalisés 30000 → 183, sans hausse : au moins 29817 THP de pertes
observées. La dernière mise à jour à zéro n'est pas dans l'historique ; ne pas
en déduire que le monstre a survécu ni calculer la part de Nymy par différence.
La dernière valeur DPS sauvegardée (21,5577) précède l'ultime entrée de 41 THP,
ce qui explique le petit écart avec la moyenne recalculée du total final.

Le dernier relevé mémoire `122342` couvre 13:23:42 → 13:26:18, avec retour
à quête 0 à 13:26:05 : il concerne la partie précédente, pas le RunID 6.
Son rejeu donne 5178 THP, dont joueurs `[2141,429,8,0]`, DoT 734 et inconnus
1866 ; ces chiffres ne doivent pas être attribués à la dernière partie.
Le schéma SQLite sauvegarde les dégâts locaux, pas encore les totaux Overall,
DoT et Unassigned : impossible de certifier un bilan complet des sources du
RunID 6 à partir de cette base. Rapport :
`artifacts/last-game-run6-20261026-review.json`. Une sauvegarde par source et
par quête est nécessaire pour éviter ce manque aux prochains contrôles.

## Incidents du 26 octobre vers 18 h 20 : crash initial puis déconnexions

L'utilisateur demande de relancer le meter en Road solo tonfa. Nouveau client
PID 23168, lancement de la 0.41.23 PID 24596. Les journaux confirment la
validation Rain et l'injection désactivée à 18:20:15 Paris, puis arrêt du
démarrage sur « Found duplicate game ». Ne pas appeler ce contrôle un faux
positif sans identifier les deux processus comptés : le code compte tous les
processus nommés mhf ou client. Aucun nouveau correctif n'est déployé.

Windows enregistre pour le client 23168 deux erreurs : 18:20:07, code
C00001A5 adresse 03A04C8D ; 18:20:16, C0000005 adresse 1002B668. Le journal
Rain 17.07.52 confirme une lecture de pointeur nul à 1002B668 (eax nul).
Le désassemblage de référence correspond à `mov ecx,[eax]` ; cela ne prouve
pas la cause amont du premier incident. La première erreur Windows précède
la validation du moteur ; ne pas conclure que l'overlay l'a causée ni l'exclure
sur cette seule chronologie. Rapports Windows conservés dans les artefacts
`rain-client-crash-20261026-events.json` et `rain-client-repeated-crash-20261026.json`.

L'overlay resté bloqué est arrêté avec PID et chemin vérifiés à 18:22:52.
L'arrêt direct était refusé car il était élevé ; un helper élevé limité à ce
seul overlay a été utilisé. Aucun jeu n'est arrêté ou relancé par l'agent.
Aucune nouvelle demande UAC ni nouvelle attache mémoire n'est faite ensuite.

Le joueur signale des répétitions sans overlay et fournit une capture d'erreur
10054. Selon la documentation Winsock Microsoft, WSAECONNRESET indique une
connexion réinitialisée par le pair ; ce code seul ne désigne pas la cause exacte.
Le client 23272 lancé à 18:21:03 ferme son journal à 17:25:07 UTC ; le client
26316 lancé à 18:25:45 le ferme à 17:27:31 UTC. Ces deux journaux montrent une
libération DirectX et une fermeture du thread de jeu, sans nouvelle exception
native dans les extraits examinés. Le lanceur lancé à 18:27:32 signale ensuite
à 18:29:20 un échec d'authentification faute de réponse à la connexion au serveur.
Les erreurs réseau récentes sont donc observées sans overlay actif ; ne pas
les assimiler automatiquement au crash natif initial ni annoncer une panne
serveur comme certaine. Aucun réglage réseau, pare-feu ou fichier du jeu modifié.
Preuves ciblées : `artifacts/rain-crash-network-evidence-20261026.json`.
Documentation : https://learn.microsoft.com/en-us/windows/win32/winsock/windows-sockets-error-codes-2

## Résistances

Dans cette session, ads19360 annonce et le client lit exactement
`47 / 33 / 23 / 49 / 40` (feu, eau, foudre, glace, dragon).
Nymy annonce `63 / 35 / 42 / 50 / 36`, contre une lecture distante de
`57 / 33 / 40 / 48 / 34`. L'écart `6 / 2 / 2 / 2 / 2` reproduit celui du relevé
précédent. Aucune correction constante n'est appliquée.

Le code d'affichage de référence à `10979A06` convertit directement `acteur+C10`
pour le premier élément. Cela ne suggère pas une correction universelle de
l'affichage à ajouter aux cinq champs bruts. L'ordre des deux derniers champs
reste à confirmer en suivant leurs libellés, avant toute alerte par élément.
Les fonctions `1033E140` et suivantes ajoutent des bonus élémentaires, et
`1033E500` un bonus commun, à partir des structures annexes des acteurs. Leur
lien avec l'écart observé reste à vérifier : les emplacements examinés étaient
nuls sur les deux acteurs lors du contrôle.

En ville, défense et résistances de combat valent zéro. Une alerte Zenith fiable
devra exclure ces états, ne considérer que les humains et comparer strictement
à 55. L'alerte distante n'est pas activée tant que l'écart n'est pas expliqué.

## Validation de l'affichage des PV

L'overlay exécuté initialement venait de `C:\Users\dasil\Downloads\mh`.
Son fichier et son journal indiquent la version 0.41.10. La 0.41.12 a ensuite
été lancée depuis `artifacts/rain-0.41.12` ; son journal confirme le démarrage
et la détection de la quête 23527. L'utilisateur confirme ensuite voir les PV.
Ce cas ne justifie donc pas une nouvelle modification du code d'affichage.
