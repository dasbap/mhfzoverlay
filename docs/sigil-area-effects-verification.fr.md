# Vérification 0.1.18

- Source compilée propre : 1666f30865eb6d109fc0bbe2011d729719a2cc7f.
- Commande : scripts/Build.ps1 avec .tools/sdk10/dotnet.exe (SDK 10.0.403).
- 311 tests simulés réussis, aucun échec ni test ignoré.
- 14 vérifications de versionnement et audit statique réussis.
- Archive autonome Windows x86 : artifacts/versions/0.1.18/win-x86.
- SHA256 RainOverlay.exe :
  98DCD090FFB2FAEB51118331F2F3498D2920DB3E6F7C6F9A8FF92F0FEDFD1F2A.
- Sources, manifeste, rapport TRX et empreintes archivés avec le binaire.

Une première compilation a échoué sur l'accès réseau à l'audit NuGet ; la
relance avec accès réseau autorisé a réussi sans désactiver cet audit.
Aucun jeu, overlay ou relevé mémoire réel lancé. Aucune publication ni push.
Le dossier original, les paramètres utilisateur et les anciennes archives ne
sont pas modifiés. Les limites de validation Rain sont décrites dans
sigil-area-effects.fr.md ; la reconnaissance effective du sigil Oath en direct
reste à vérifier sur demande explicite.
