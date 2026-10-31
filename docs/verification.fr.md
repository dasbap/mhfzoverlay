# Vérifications du 31 octobre 2026

## Résultat

- **79 tests réussis, 0 échec, 0 ignoré**, en Release, cible .NET 10.
- Application WPF Windows x86 autonome compilée avec SDK **10.0.403**,
  runtime embarqué **10.0.14**. Aucun runtime à installer pour l'exécutable.
- Aucun avertissement de compilation ni erreur lors de la compilation finale.
- Script de compilation complet exécuté : restauration, tests simulés,
  compilation autonome et audit statique. Deux tests supplémentaires sur le
  changement de groupe et la durée d'affichage des pertes ont ensuite réussi.
- Binaire : `artifacts/win-x86/RainOverlay.exe`, **132 028 043 octets**.
- SHA-256 : `F63033B5A217CB574981909C75791CD4EFF1B049758101067031CD9D47348A08`.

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
correspondants restent explicitement indisponibles ou estimés. Toute validation
interactive ou en jeu attend une demande explicite de l'utilisateur.
