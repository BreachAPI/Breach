# Stripped libraries

These references let the solution build without a local game installation, including in CI. They are generated from an unpatched Axiom Verge **1.65.6.72** installation (Steam `earlyaccess` beta).

- `AxiomVerge.exe`: stripped game with publicized game types; member visibility is preserved.
- `pub_AxiomVerge.exe`: stripped game with publicized game types and members.
- `MMHOOK_AxiomVerge.dll`: hooks generated from the same clean, type-publicized game using MonoMod 22.7.31.1, with `On` and `OnIL` namespaces. The installer generates its runtime counterpart.
- `FNA.dll`: stripped FNA 23.4.0.0.
- `log4net.dll`: stripped log4net 1.2.13.0.
- `Newtonsoft.Json.dll`: stripped Newtonsoft.Json 12.0.0.0 (file version 12.0.3.23909).

The stripped assemblies have no implementation bodies or embedded resources. Do not copy them over the game's runtime assemblies. Regenerate from clean vanilla files so the references do not expose members injected by Breach.

The vanilla game references FNA 16.12.0.0 while shipping FNA 23.4.0.0; this mismatch is already present in the original installation.
