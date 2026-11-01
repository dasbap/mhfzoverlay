# Vérification de la palette 0.1.5 — 1er novembre 2026

Build archivée depuis le commit propre `c2d9b8f813bdfd30d65efbe54caf104ff12f8df2`.
**115 tests réussis**, dont 15 mesures de contraste sur le dictionnaire XAML
réel, et **14 contrôles de versionnement** réussis. Audit statique validé.

L'ancienne instance a été laissée intacte tant que son état n'était pas lisible.
Après ouverture du menu Général et confirmation de l'état « Lecture arrêtée. »,
elle a été fermée normalement et la version 0.1.5 a été ouverte.

Le menu Général et l'onglet Affichage ont été examinés via des captures limitées
à la fenêtre propre de RainOverlay (`PrintWindow`). Les textes du bouton accentué,
des panneaux, des cases à cocher et des curseurs sont visibles. La liste de
fréquences a été ouverte puis refermée par automatisation UI : les deux options
étaient visibles et la sélection est restée à 50 ms. Aucun bouton de connexion
n'a été invoqué par ces vérifications ; la lecture reste contrôlée par l'utilisateur.

Le contraste du HUD sur une scène blanche est calculé par les tests. Aucun
combat, nombre flottant en jeu ou mesure de compatibilité Rain n'a été validé.
Le résultat ne constitue pas une certification d'accessibilité complète.

SHA-256 de l'exécutable :
`23703A159F6F36847645F8E4139F8F9E7E2F2880FBBAF41B82B7FA11DE8CC1F7`.
Les sources, le manifeste et le TRX sont conservés dans
`artifacts/versions/0.1.5/win-x86`.
