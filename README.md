# Package Bundler 説明書

**バージョン 0.0.2**　／　Author: OrcaFox（Tail＆Tide）

こんなことができる Unity エディタ拡張です！

- 既存プロジェクトやダウンロードした BOOTH 商品から、毎回使うツールなどを 1 つの「まとめパッケージ」にする
- まとめパッケージを新規プロジェクトにボタン 1 つで追加
- ダウンロードした更新版をポップアップでお知らせして、まとめパッケージと、使っているプロジェクトに入れる
- アバターごとに「入れる・入れない」を 1 つずつ選べるプリセット機能

---

## 目次

<div class="toc">
<a href="#env">1. 動作環境</a><br>
<a href="#install">2. 導入のしかた</a><br>
<a href="#usage">3. 使用方法</a><br>
<span class="tree">├ <a href="#usage-project">既存プロジェクトからまとめパッケージを作成</a></span><br>
<span class="tree">├ <a href="#usage-booth">ダウンロードした BOOTH 商品からまとめパッケージを作成</a></span><br>
<span class="tree">├ <a href="#usage-bundle">パッケージの一覧と設定</a></span><br>
<span class="tree">├ <a href="#usage-updates">更新版のポップアップ</a></span><br>
<span class="tree">├ <a href="#usage-import">インポート</a></span><br>
<span class="tree">└ <a href="#usage-preset">プリセット作成</a></span><br>
<a href="#trouble">4. 困ったとき</a><br>
<a href="#uninstall">5. アンインストール</a><br>
<a href="#terms">6. 利用規約</a><br>
<a href="#history">7. 更新履歴</a><br>
<a href="#english">8. English summary</a>
</div>

---

<a id="env"></a>

## 1. 動作環境
- Unity 2022.3.22f1（VRChat のアバター／ワールド制作で使うバージョン）
- Windows（Mac での動作は未確認です）

---

<a id="install"></a>

## 2. 導入のしかた
導入方法は 2 つあります。**どちらか片方だけ**入れてください。

### A. .unitypackage で入れる

1. Unity でプロジェクトを開く
2. メニュー「Assets → Import Package → Custom Package...」を選ぶ
3. `PackageBundler_v0.0.2.unitypackage` を選んで「Import」

> ダブルクリックで開けないときは、この方法か、ファイルを Unity の「Project」ウィンドウにドラッグ＆ドロップしてください。

### B. VCC（VRChat Creator Companion）で入れる

1. https://orcafox-tailandtide.github.io/package-bundler/ を開いて「Add to VCC」を押す
   （手動で追加するときの URL: `https://orcafox-tailandtide.github.io/package-bundler/index.json`。ALCOM でも使えます）
2. VCC の「Manage Project」で「Package Bundler」を追加する

A の方法で入れていた場合、`Assets/PackageBundler` は自動で取り除かれます。

### 開き方

メニュー「**Tools → Package Bundler**」

---

<a id="usage"></a>

## 3. 使用方法
まとめパッケージの作り方は 2 通りあります。どちらも「まとめる」タブで行います。

<a id="usage-project"></a>

### 既存プロジェクトからまとめパッケージを作成
既存プロジェクトに入っているツールなどから、まとめパッケージを作ります。<br>
新しいプロジェクトを、既存プロジェクトと同じツールなどがそろった状態から始めたいときに便利です。

#### ステップ 1　「このプロジェクトから追加」を押す

<img src="Packages/com.orcafox-tailandtide.package-bundler/Documentation~/img/10_project_step1.png" alt="「このプロジェクトから追加」" width="420">

既存プロジェクトで Package Bundler を開き、「**このプロジェクトから追加**」（1）を押します。

#### ステップ 2　入れるフォルダを選んで登録する

<img src="Packages/com.orcafox-tailandtide.package-bundler/Documentation~/img/11_project_pick.png" alt="フォルダを選ぶ画面" width="420">

1. まとめパッケージに入れたいフォルダにチェック（1）を入れる
2. パッケージ名（2）を確認する。元の `.unitypackage` が見つかったものは元の名前、見つからないもの（中身が少しでも違うものを含む）はフォルダ名が入ります（書き換えもできます）
3. 「**登録する**」（3）を押す

- 衣装やアバターなどは自動で最初からオフになっています。※ツールなどと一緒にパッケージしたい場合は手動でオンにしてください。
- 元の名前で登録されたものには、更新版のお知らせも出ます。
- すでに一覧にあるものと中身が同じときは、追加されません。

<a id="usage-build"></a>

#### ステップ 3　まとめパッケージを作成する
<img src="Packages/com.orcafox-tailandtide.package-bundler/Documentation~/img/12_project_build.png" alt="まとめパッケージを作成" width="420">

1. 登録したものが一覧（1）に入ったことを確認する
2. 「**まとめパッケージを作成**」（3）を押す

- 「このツール自身もまとめに入れる」（2）をオンにすると、まとめパッケージを入れたプロジェクトですぐこのツールが使えます（VCC 版では表示されません）。
- 保存中は、ボタンの場所に「保存中…」のバーが出ます。その間も Unity は使えます（スクリプトのコンパイルは、保存が終わるまで待ちます。再生すると保存は中止になるので、あとでもう一度保存してください）。
- 作成するとボタンが「保存済み」になり、下の「保存先フォルダを開く」で作成したファイルの場所が開きます。一覧を変えると「変更を保存」になります。

<a id="usage-booth"></a>

### ダウンロードした BOOTH 商品からまとめパッケージを作成
ダウンロードした `.unitypackage` や BOOTH の `.zip` から、まとめパッケージを作ります。

#### ステップ 1　ファイルをドラッグ＆ドロップする

<img src="Packages/com.orcafox-tailandtide.package-bundler/Documentation~/img/20_booth_step1.png" alt="追加エリア" width="420">

ファイルを追加エリア（1）にドラッグ＆ドロップします。ウィンドウのどこにドロップしても OK です。クリックしてファイルを選ぶこともできます。

- BOOTH の zip は解凍しなくて OK です。中の `.unitypackage` を取り出して登録します（複数入っているときは、登録するものを選ぶ画面が出ます）。
- 新しく追加したものは、一覧の一番上に入ります。
- 一覧にあるパッケージの別バージョンを入れると、差し替えるか聞かれます（「別のパッケージとして追加」も選べます）。
- lilToon や Modular Avatar など、**VCC で入れているものは登録しないでください**（二重に入ります）。

#### ステップ 2　まとめパッケージを作成する

「既存プロジェクトから」の[ステップ 3](#usage-build)と同じです。

<a id="usage-bundle"></a>

### パッケージの一覧と設定
<img src="Packages/com.orcafox-tailandtide.package-bundler/Documentation~/img/30_list.png" alt="パッケージの一覧と設定" width="420">

| 番号 | 名前 | できること |
| --- | --- | --- |
| 1 | ≡ | ドラッグで並び順を変えます |
| 2 | チェックボックス | まとめパッケージに入れるかどうか。外すと「インポート」タブにも出なくなります |
| 3 | 差し替え | 別のファイル（更新版など）に入れ替えます。追加したばかりで、開いているプロジェクトに入っていないものは、一度だけ「インポート」になります |
| 4 | × | 一覧から外します。保存するまでは「元に戻す」で戻せます |
| 5 | 更新版のお知らせ | 新しいバージョンが見つかると出ます。「これに差し替え」で入れ替えます |
| 6 | 設定 | まとめパッケージの保存先、更新版を探す場所、起動時のお知らせを設定します |

- 2 つのパッケージに同じファイルが入っていたら、上にある方の中身が使われます（例: 同じシェーダーを同梱しているツールなど）。新しく追加したものは一番上に入るので、優先したいものがあれば ≡ で並べ替えてください。
- 更新版は、一覧のパッケージと同じフォルダと「更新版を探す場所」から探します（zip の中も探します）。ファイル名が同じで番号が大きく（例: `lilToon_1.8.3` → `lilToon_1.9.0`）、中身も同じ商品だと判断できたものを更新版とみなします。
- **更新版の判定は外れることがあります。** 番号だけが違う別の商品が出たり、中のファイルが大きく作り直された更新版が出なかったりします。差し替える前に名前を確認してください。
- ファイルが見つからないときは「参照先を変更」が出ます。格納先を変えた場合は、ここで指定し直してください。
- 右上のボタンで日本語／英語を切り替えられます。

<a id="usage-updates"></a>

### 更新版のポップアップ
ダウンロードした更新版があると、Unity の起動後にポップアップでお知らせします。確認は裏で行うので、その間も Unity は使えます。メニューから Package Bundler を開いたときも確認します。

#### ステップ 1　まとめパッケージの中身を更新する

<img src="Packages/com.orcafox-tailandtide.package-bundler/Documentation~/img/40_popup_bundle.png" alt="まとめパッケージの更新を確認するポップアップ" width="320">

いらないもののチェックを外して「**○ 個を更新**」を押します。右側のオレンジの文字が、新しいバージョンです。

#### ステップ 2　プロジェクトにインポートする

<img src="Packages/com.orcafox-tailandtide.package-bundler/Documentation~/img/41_popup_import.png" alt="プロジェクトへのインポートを確認するポップアップ" width="320">

まとめパッケージの保存が終わると、続けて出ます。いらないもののチェックを外して「**○ 個をインポート**」を押します。

- まとめパッケージがもう最新なら、ステップ 2 だけが出ます。どちらもなければ何も出ません。
- 更新しないときは、× で閉じてください。メニューから Package Bundler を開くと、もう一度出ます。
- 起動時に出したくないときは「起動時に更新を確認する」をオフにしてください。「まとめる」タブの設定でも切り替えられます。
- 「変更を保存」を押していない変更があるときは、ポップアップは出ません。
- 「インポート」タブで選んでいるプリセットでオフのものは、ステップ 2 には出ません。
- 入っている ver. は、ファイルの中身を、前に一覧に入っていた ver. や「更新版を探す場所」にある ver. と比べて判断します。
- 中身は違うのに入っている ver. が分からなかったものは、「どちらが新しいか分からないもの」にチェックなしで出ます。
- 自分で書き換えたファイルも、更新版の中身で上書きされます。残したいファイルがあるときは、「インポート前に中身の確認画面を出す」をオンにして、そのファイルのチェックを外してください。
- 新しい ver. でなくなったファイルは、プロジェクトに残ります（Unity の通常のインポートと同じです）。
- VCC で入れたものは対象外です。VCC で更新してください。

#### このツール自身の更新

新しいバージョンが出ると、画面の上に「新しいver.○○ があります」と出ます。

1. 「**BOOTH を開く**」を押して、zip を「更新版を探す場所」にダウンロードする
2. Unity に戻ると、ボタンが「**インポート**」に変わるので押す（解凍しなくて OK です）

- VCC 版では、VCC で更新してください。
- 新しいバージョンがあるかは、Unity を起動してから画面を最初に開いたときに、GitHub に 1 回だけ問い合わせます。プロジェクトやパッケージの情報は送りません。

<a id="usage-import"></a>

### インポート
まとめパッケージを、開いているプロジェクトに入れるタブです。

<img src="Packages/com.orcafox-tailandtide.package-bundler/Documentation~/img/02_import_all.png" alt="「インポート」タブ" width="420">

| 番号 | 名前 | できること |
| --- | --- | --- |
| 1 | プリセット | 使うプリセットを選びます |
| 2 | ＋ ／ 名前変更 ／ × | プリセットを作る／名前を変える／削除する |
| 3 | 個数 | 入れるパッケージの数 |
| 4 | チェックの一覧 | 入れるパッケージ |
| 5 | インポート前に中身の確認画面を出す | オンにすると、ファイル単位でチェックを外せます |
| 6 | 「○○」でインポート | チェックしたパッケージを入れます |

最初からある「**すべて**」は全部入るプリセットで、編集・削除はできません。

<a id="usage-preset"></a>

### プリセット作成
アバターごとに入れる中身を変えたいときに作ります。例として、Pose_v1.0 と Shader_v3.1 を入れない「マヌカ用」を作ります。

#### ステップ 1　新しいプリセットを作る

<img src="Packages/com.orcafox-tailandtide.package-bundler/Documentation~/img/03_preset_name.png" alt="名前を入れるところ" width="420">

1. **＋**（1）を押す
2. 名前（2）に「マヌカ用」と入れる
3. **決定**（3）を押す（Enter でも可）

チェックの状態は、それまで選んでいたプリセットからコピーされます。

#### ステップ 2　入れないもののチェックを外す

<img src="Packages/com.orcafox-tailandtide.package-bundler/Documentation~/img/04_import_manuka.png" alt="マヌカ用プリセット" width="420">

1. プリセットが「マヌカ用」になっている（1）
2. チェックの変更は**自動で保存**されます（2）
3. 「全部オン／全部オフ」（3）でまとめて切り替えられます
4. 入れないもののチェックを外す（5）。入れる数（4）も変わります
5. 「**『マヌカ用』でインポート**」（6）を押す

パッケージを更新版に差し替えても、プリセットはそのまま使えます。

---

<a id="trouble"></a>

## 4. 困ったとき
**メニューに「Tools → Package Bundler」が出ない**
Console の赤いエラーを確認してください。ほかのツールのエラーでも読み込まれないことがあります。

**更新版のお知らせが出ない**
更新版が探す場所にあるか、ファイル名の数字以外の部分が同じかを確認してください。名前が変わった場合や、中のファイルが大きく作り直された場合は出ないことがあるので、「差し替え」で手動で入れ替えます。

**更新版のポップアップが出ない**
「まとめる」タブの設定の「起動時に更新を確認する」がオンか確認してください。「変更を保存」を押していない変更があるときも出ません。× で閉じたものは、メニューから Package Bundler を開くともう一度出ます。

**別の商品が「更新版」として出る**
名前が番号だけ違い、同じファイルをたくさん同梱している商品で起きることがあります。ポップアップではチェックを外してください。

**メニューに Package Bundler が 2 つ出る**
VCC 版が入っているプロジェクトに、.unitypackage 版（またはそれを含むまとめパッケージ）を入れると起きます。`Assets/PackageBundler` フォルダを削除してください。

**「ファイルが見つかりません」と出る**
パッケージのファイルを移動・削除しています。「参照先を変更」で選び直すか、× で外してください。

---

<a id="uninstall"></a>

## 5. アンインストール
- **.unitypackage 版**: `Assets/PackageBundler` フォルダを削除します。
- **VCC 版**: VCC の「Manage Project」で Package Bundler を外します。

---

<a id="terms"></a>

## 6. 利用規約
- **再配布禁止**（一部だけの配布や、ほかの商品への同梱も含みます）
- **商用利用禁止**

### 開発について

このツールの開発には、Anthropic の AI「Claude」を使用しています。

---

<a id="history"></a>

## 7. 更新履歴
- **0.0.2**
  - 更新版があると、Unity の起動時にポップアップで知らせて、まとめパッケージとプロジェクトに入れられるように
  - 新しく追加したものを、一覧からそのままインポートできるように
  - まとめパッケージの保存中も Unity を使えるように
  - 新しく追加したものを一覧の一番上に入れるように
  - このツール自身の新しいバージョンをお知らせするように
  - 名前が似ているだけの別の商品が、更新版として出にくいように
  - zip の中に同じ名前のパッケージが 2 つあると、片方が消えることがあったのを修正
  - 保存の途中で Unity が落ちても、一覧の設定が消えにくいように
  - シーンを開いたり再生したりしたあとに、文字が化けることがあったのを修正
  - zip の中のファイル名に番号がないとき、zip の名前の番号で新しさを比べるように
- **0.0.1**
  - 更新版のお知らせが出ないことがあったのを修正（深いフォルダ、zip の中、番号のない名前）
  - 更新版を探している間の表示を追加
  - 「このプロジェクトから追加」で、中身が少しでも違うものには元の名前を付けないように
  - MochiFitter は、あとから入れた変換プロファイルを入れないように
  - ボタンの角に黒い点が出るのを修正
- **0.0.0**　初版

---

<a id="english"></a>

## 8. English summary
**Package Bundler** makes one *bundle package* from the tools in an existing project or from the BOOTH packages you downloaded, and lets you import it into a new project with one click. Presets let you choose what to import for each avatar.

- **Requirements**: Unity 2022.3.22f1 (VRChat), Windows recommended.
- **Install** (choose one): import `PackageBundler_v0.0.2.unitypackage` via *Assets → Import Package → Custom Package...*, or add `https://orcafox-tailandtide.github.io/package-bundler/index.json` to VCC / ALCOM. Installing the VCC version removes the old `Assets/PackageBundler` folder.
- **Open**: *Tools → Package Bundler*. Switch the language with the toggle at the top right.
- **Bundle tab**: drop packages (or BOOTH .zip files as they are) anywhere in the window, drag ≡ to reorder (higher entries win when files overlap), replace or remove them (*Undo* is available until you save), and press *Build bundle* / *Save changes*. *Add from this project* registers tools already in the open project (found original packages keep their names). Newer versions found next to your packages or in the update search folder are shown with a *Replace* button. Detection compares names and contents and can be wrong, so check the name before replacing. New packages go to the top of the list, and a package that is not in the open project yet shows *Import* once instead of *Replace*. The bundle is saved in the background.
- **Update popups**: after Unity starts, the tool checks for downloaded updates in the background. It first offers to update the bundle, then to import the updated packages into the open project. Packages turned off in the selected preset are not listed, and packages whose installed version can't be determined are listed unchecked. No popup appears while the list has unsaved changes. Turn off *Check for updates at startup* to stop the popups at startup; opening the tool from the menu still checks.
- **Updating this tool**: when a new version is out, a band at the top opens BOOTH. Download the zip into the update search folder and the button becomes *Import*. The tool asks GitHub for the latest version number once per Unity session, when its window is first opened, and sends no project or package information.
- **Import tab**: pick or create a preset, check the packages to include (changes are saved automatically), and press *Import*. The chosen preset is remembered per project.
- **Uninstall**: delete `Assets/PackageBundler`, or remove the package in VCC.
- **Terms**: redistribution is prohibited. Commercial use is prohibited.
- **Development**: this tool was developed with the help of Claude, an AI by Anthropic.

---

Package Bundler　Author: OrcaFox（Tail＆Tide）
