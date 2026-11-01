# Vérification des noms — 0.1.8, 1er novembre 2026

Build autonome depuis le commit propre
`8b8d0e5e293460da7a48803e4d6576410fca41b1`.

- **152 tests réussis**, aucun échec ou test ignoré.
- 22 tests supplémentaires : entrées du catalogue et trois noms alternatifs
  fixes, identifiants invalides, marqueurs inconnus, distinction UNKNOWN/UNK,
  et refus de deviner les six variantes dépendantes du rang.
- **14 contrôles de versionnement** et audit statique validés.
- Catalogue source et copie comparés par SHA-256 : identiques.
- Aucun nouveau lecteur, offset, appel réseau ou dépendance dans l'application.
- Ancien projet inchangé ; licence et attribution conservées.

Aucun lancement du jeu, de sonde ou de nouvelle instance de l'overlay. L'instance
en cours n'a pas été arrêtée. L'association visuelle en jeu et les éventuels
remappages privés de Rain ne sont pas validés par ces tests. Les variantes
contextuelles restent sous leur identifiant.

Archive : `artifacts/versions/0.1.8/win-x86`.
SHA-256 de l'exécutable :
`0DAC7930100EC1A75B8E352037DBE187029D598A611DBA8ACAC48AB71499E95D`.
