# MergeTales (UPM package)

Free, MIT-licensed Unity 6 merge-2 game framework with story and decoration layers.

**Status:** pre-alpha (0.0.1). Public APIs are not stable.

## Install

In Unity Package Manager → Add package from git URL:

```
https://github.com/IOTA8/MergeTales.git?path=/Packages/com.iota8.mergetales
```

Or embed / reference the package folder locally while developing.

## Assemblies (week 0)

| Assembly | Notes |
|---|---|
| `MergeTales.Core` | Pure C# (`noEngineReferences`) |
| `MergeTales.Data` | ScriptableObject / content bridge |
| `MergeTales.Save` | Save DTOs and storage |
| `MergeTales.View` | Board / UI / input |
| `MergeTales.Editor` | Editor tools |
| `MergeTales.Tests.*` | EditMode and PlayMode tests |

See the repository README for contribution and CI details.
