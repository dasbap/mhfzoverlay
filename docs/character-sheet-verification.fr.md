# Vérification de la fiche RPG — 0.1.16

Build local depuis les sources propres du commit 62faf26, avec scripts/Build.ps1,
SDK .NET 10.0.403. 286 tests simulés réussis, 14 contrôles de versionnement,
compilation Windows x86 autonome et audit statique réussis. Une erreur de
nullabilité du tuple des talents automatiques a été corrigée avant ce build.

Archive immuable : artifacts/versions/0.1.16/win-x86.
SHA256 RainOverlay.exe :
F7241E6E439E55B6DC0469DAB004068A08659F42E1F7EF8E2BD7D8FDBF0E9882.
Le manifeste build.json, le rapport TRX, sources.zip et les hashes sont archivés
avec l'exécutable. Le tag v0.1.16 désigne le commit source du build.

Vérifications nouvelles : stabilité et lectures partielles des statistiques,
sentinelles, résistance non finie, absence de PV/endurance de combat en ville,
listes de talents partielles/instables/inconnues, sources des talents automatiques,
correspondance des onze talents fournis par l'utilisateur, attaque de l'arme
séparée de l'attaque du personnage et absence de total quand la classe/attaque
native manque. Le badge Z dépend d'un token exact connu, jamais d'un nom supposé.
L'exporteur du catalogue a reproduit exactement le SHA256 de la ressource.

Un relevé direct ponctuel autorisé, sans journal mémoire enregistré, a précédé
la correction du masquage des PV/endurance en ville. Les captures fournies
confirment défense 2600, attaque d'arme 1423, attaque personnage 2313 et les cinq
résistances 4/19/42/35/26. Les talents actifs correspondent également aux captures.
Les PV/endurance et talents Zénith en quête ne sont pas validés par ces images.
La conversion de l'attaque a été confrontée à la lance observée ; les autres
classes reprennent les unités d'affichage du tableau source, sans relevé réel.

Ni le jeu ni l'overlay n'ont été lancés ou redémarrés. La nouvelle fiche WPF n'a
pas été ouverte : géométrie, rendu et ressources en exécution restent à vérifier
lors d'une demande de lancement. Pas de preuve de compatibilité permanente Rain.
Aucune écriture dans le jeu, aucun droit Windows administrateur ni UAC.

Points de talents par pièce, niveaux d'armure, couleurs selon niveau/rareté et
apparences 3D demeurent indisponibles ; aucune déduction depuis les décorations.
Détails et provenance : character-sheet.fr.md. Original conservé ; commits
locaux uniquement, aucun push et aucune publication.
