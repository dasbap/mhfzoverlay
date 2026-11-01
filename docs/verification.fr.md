# Vérifications du 31 octobre 2026

Ce rapport concerne la build historique 0.1.2. Le versionnement et la build
0.1.3 sont vérifiés dans [le rapport du 1er novembre](versioning-verification.fr.md).

## Résultat

- **98 tests réussis, 0 échec, 0 ignoré**, en Release, cible .NET 10.
- Application WPF Windows x86 autonome compilée avec SDK **10.0.403**,
  runtime embarqué **10.0.14**. Aucun runtime à installer pour l'exécutable.
- Aucun avertissement de compilation ni erreur lors de la compilation finale.
- Restauration, tests simulés, compilation autonome et audit statique exécutés.
  Version d'interface **0.1.2**. Un accès réseau NuGet temporairement refusé
  a interrompu la première restauration ; elle a ensuite réussi, sans désactiver
  la vérification des dépendances. La compilation a été terminée sans restauration.
- Binaire : `artifacts/win-x86-floating/RainOverlay.exe`, **132 060 299 octets**.
- SHA-256 : `874986C178E37F5B2DC7D9D9C79D8B562BC6B68B32DC6BF2642F0F54C54B7DC1`.
- Versions précédentes conservées dans leurs dossiers ; aucune application arrêtée.

Le binaire embarque WPF et .NET : sa taille ne représente pas une mesure de sa
consommation RAM ou CPU. Ces consommations n'ont pas été mesurées sans lancement.

## Couverture

Les tests repris de l'ancien projet utilisent des dictionnaires/délégués de
mémoire simulée : signatures Rain, relais connu à adresse variable, altération
des six autres signatures, forme du relais, PE incohérent, lectures tronquées,
monstres chargés, noms japonais, pertes de PV et attribution multijoueur prudente.

Les nouveaux tests couvrent adresses nulles/invalides, débordements, tailles
excessives, lectures partielles, fermeture simulée, refus des signatures inconnues
avant toute lecture métier, décodage des bornes PV, pourcentage absent sans
maximum explicite, confirmation des PV, chargements, changements de zone pendant
la lecture, rupture de ligne de base après indisponibilité et remplacement de
membre du groupe sans transfert de totaux. Une baisse reste visible une seconde
sans être comptée plusieurs fois.

Huit tests du graphique couvrent l'effacement en l'absence de données, la
distinction entre zéro observé et joueur inconnu, les séries individuelles
estimées, la borne de 241 points sur 60 secondes, le filtrage des rafraîchissements
de l'UI, les nouveaux combats, les horodatages inversés et les valeurs non finies.
Le tracé WPF n'ajoute aucune dépendance tierce et ne lit pas la mémoire du jeu.

Onze tests supplémentaires couvrent les nombres flottants et leurs paramètres :
pas de rejeu à la connexion, pas de doublon malgré le dernier coup persistant,
regroupement de baisses proches sans prolonger leur durée, expiration à 800 ms,
trois nombres maximum, masquage sans données ou après désactivation, remplacement
du monstre, remise à zéro des compteurs, longues pauses et absence d'attribution
inventée à un joueur. Les paramètres existants conservent leurs valeurs ; les
nouvelles positions et tailles sont bornées, sans accès aux fichiers utilisateur
pendant ces tests.

L'audit contrôle aussi que les styles de fenêtre ne sont modifiés que dans
`FloatingDamageWindow` avec son propre handle et qu'aucun appel de prise de
premier plan forcée n'est présent. Le rendu visuel et le passage réel des clics
n'ont pas été testés en lançant l'application.

L'organisation XAML a été examinée : contrôles dans `ControlsWindow`, cartes de
PV et graphique dans `MainWindow`, widgets masqués sans données, menu fermé par
défaut. Les références visuelles HunterPie ont été consultées et comparées au
menu de l'ancien overlay. Cela ne constitue pas une validation visuelle de
l'application en cours d'exécution.

Le contrôle statique vérifie les droits `0x410`, le manifeste `asInvoker` dans
les sources et dans le PE compilé, et l'absence des API d'écriture, d'injection,
de hooks, de privilège debug et de lancement de processus. Ce contrôle complète
les tests ; il ne démontre pas l'acceptation par la protection Rain.

Les empreintes des fichiers source identifiés dans `source-hashes.json` ont été
revérifiées après les travaux : elles sont inchangées. Le dépôt original avait
déjà des modifications locales, conservées. Les paramètres de l'original n'ont
pas été importés ni modifiés. Seul le nouveau dépôt reçoit des commits locaux.

## Non exécuté / restant à valider

**Aucun lancement de jeu, d'overlay, ni de sonde mémoire réelle.** Aucun contrôle
visuel interactif, test de coexistence avec d'autres overlays, mesure de charge,
ni essai de connexion à un client Rain. Pas de push, publication ou installation
système. SDK et dépendances placés uniquement dans `.tools`, ignoré par Git.

Les erreurs Rain antérieures **048-119** et **012-22** constituent une
incompatibilité signalée pour l'ancien overlay. L'acceptation de cette nouvelle
application reste inconnue. Le changement de nom n'est pas une correction.
L'application propose un arrêt et un journal de signalement manuel sous
`%LOCALAPPDATA%\RainOverlay\compatibility.log` ; elle ne prétend pas détecter
automatiquement le motif de fermeture décidé par Rain.

Fonctions encore absentes : maximum réel et pourcentage en lecture live,
statuts détaillés du monstre, projection des dégâts au-dessus du monstre,
attribution exhaustive des dégâts individuels et effets différés. Les champs
correspondants sont masqués sans données ou marqués comme estimés. Toute validation
interactive ou en jeu attend une demande explicite de l'utilisateur.
