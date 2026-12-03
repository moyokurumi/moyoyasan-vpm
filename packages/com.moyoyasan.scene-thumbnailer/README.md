# Moyo Scene Thumbnailer

UnityのProject欄でシーンのアイコンにアバターのサムネイルを表示します。
対応確認の基準: Unity 2022.3.22f1 / Windows / Built-in Render Pipeline。VRChat SDKやModular Avatarへの依存はありません。

1. Humanoidアバターが1体入ったシーンを保存。
2. Project欄でシーンを選択 → 右クリック → Moyo Scene Thumbnailer → Generate or Update Selected。
3. フォルダごと撮影する場合は Generate in Selected Folders。表示を戻す場合は Hide Selected Previews。

PNGは初回の撮影時に Assets/Moyoyasan/SceneThumbnailer/Thumbnails に生成します。シーン本体は変更されません。
ビルド時にだけ適用されるギミック等の見た目は反映されない場合があります。

## 旧Assets版からの移行
VCCで入れる前に、旧版の Assets/Moyoyasan/SceneThumbnailer/Editor か、初期版の Assets/!!_Scene/moyo_sagyo/SceneThumbnails/Editor に残る本ツールのスクリプトだけを、プロジェクト外へ退避してください。既存の Thumbnails はそのまま残してください。