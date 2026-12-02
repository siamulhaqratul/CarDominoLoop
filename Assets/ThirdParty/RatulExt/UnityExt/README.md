# UnityExt
A bunch of helpful extension methods for Unity Engine

#### Installation:
Add "HAS_ADDRESSABLE_UNITYEXT" to scripting defines if addressable systems is installed and you wish to use it.
Add following entry in your manifest.json as follows:
```C#
"com.ratul.unityext": "https://github.com/Ratul/UnityExt.git"
```


Since unity does not support git dependencies, you need the following entries as well:
```C#
"com.ratul.attributeext2": "https://github.com/Ratul/NaughtyAttributes",
"com.ratul.editorutil": "https://github.com/Ratul/EditorUtil.git"
```
Add them into your manifest.json file in "Packages\" directory of your unity project, if they are already not in manifest.json file.