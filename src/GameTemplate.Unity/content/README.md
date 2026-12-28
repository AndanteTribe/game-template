# GameTemplate.Unity

## Unity Editor の初回起動

Unity Hub から `src/GameTemplate.Unity.Unity` を Unity Editor `UNITY_EDITOR_VERSION_PLACEHOLDER` で開きます。初回はパッケージの取得にインターネット接続が必要です。

## 初回起動時にダイアログが表示された場合

### 「Enter Safe Mode?」が表示されたら

**Ignore** を選択して、インポートが終わるまでお待ちください。初回は NuGetForUnity が依存パッケージを復元する前にコンパイルが始まり、エラーが出ることがあります。復元が終わると自動で再コンパイルされます。

![Enter Safe Mode? ダイアログ。中央の Ignore を選択](docs/images/enter-safe-mode.png)

インポート後もエラーが残る場合は、**Window → General → Console** でパッケージの復元に失敗していないか確認してください。次回起動時にも同じダイアログが表示されたら、**Enter Safe Mode** を選択して原因を調べてください。

### 「Importing a scoped registry」が表示されたら

**Close** を選択してください。プロジェクトに設定済みの OpenUPM が Package Manager で利用可能になったことを知らせる通知です。レジストリを手動で追加する必要はありません。

![Importing a scoped registry ダイアログ。右下の Close を選択](docs/images/openupm-close.png)

<details>
<summary>参考：OpenUPM が表示されている設定画面</summary>

通知の背後にある **Project Settings → Package Manager → Scoped Registries** に `OpenUPM` が表示されます。

![Scoped Registries に登録された OpenUPM とスコープ jp.andantetribe](docs/images/openupm.png)

</details>

## APM スキルの自動同期

GitHub Actions で APM スキルの同期用プルリクエストを自動作成する場合は、リポジトリの **Settings → Actions → General → Workflow permissions** で **Allow GitHub Actions to create and approve pull requests** にチェックを入れ、**Save** を選択してください。
