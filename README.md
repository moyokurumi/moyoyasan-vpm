# Moyoyasan VPM

Moyoyasanの無料UnityツールをVRChat Creator Companion (VCC)から導入できます。

## VCCに追加

1. VCCで Settings → Packages → Add Repository を開きます。
2. https://moyokurumi.github.io/moyoyasan-vpm/index.json を入力し、リポジトリを追加します。
3. Manage Project でインストールしたいツールを追加します。

- [Moyo Scene Thumbnailer](packages/com.moyoyasan.scene-thumbnailer/README.md): UnityのProject欄にシーンのサムネイルを表示します。

## リリース整理

ソースは packages 以下です。PowerShell 7で Build-Vpm.ps1 を実行すると、ローカルにZIPと一覧を生成します。既公開バージョンのZIPはローカルにも残してから一覧を再生成してください。