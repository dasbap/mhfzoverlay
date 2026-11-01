# Vérification du HUD compact 0.1.7 — 1er novembre 2026

Build autonome Windows x86 compilée depuis le commit propre
`27d7479acb045cc1d1c3a72f9c7396f83a5dfb08`.

- **130 tests réussis**, aucun échec ou test ignoré.
- Huit tests supplémentaires sur la politique d'affichage du HUD compact.
- **14 contrôles de versionnement** réussis ; audit statique validé.
- Aucun avertissement ou erreur lors de la compilation.
- Version archivée avec sources, manifeste et rapport TRX dans
  `artifacts/versions/0.1.7/win-x86`.

La politique testée masque le groupe compact et le graphique dans le cas de la
capture utilisateur : groupe lisible, résistances disponibles, mais aucun dégât
observé. Un total observé sans attribution n'invente pas de lignes de joueurs.
Les attributions connues restent affichables avec un DPS récent nul. Les options
désactivées et les valeurs non finies/négatives restent masquées.

Le XAML et le rendu ont été examinés : largeur compacte 320 px, tracé de 85 px,
lignes de groupe sans résistances ni statut d'emplacement, widgets PV de 260 px.
Les positions et options précédentes restent chargées via le magasin partagé.
Le mode compact est activé par défaut si le champ n'existe pas encore.

L'instance utilisée pendant le combat n'a pas été redémarrée. Aucun lancement
de la nouvelle version, de jeu ou de sonde, et aucune connexion au jeu par ces
vérifications. Le rendu réel de cette version n'est donc pas validé dans une
fenêtre ouverte ; les mesures ci-dessus proviennent des sources compilées.
La compatibilité permanente Rain reste non validée. Aucun push ni publication.

SHA-256 de l'exécutable :
`A781336720D3C59BF4313C2738E5363F6BF300440E8E759A46F714EC4BEA2B94`.
