# Package Bundler 説明書

**バージョン 1.0.1**　／　Author: OrcaFox（Tail＆Tide）

こんなことができる Unity エディタ拡張です！

- 既存プロジェクトやダウンロードした BOOTH 商品から、毎回使うツールなどを 1 つの「まとめパッケージ」にする
- まとめパッケージを新規プロジェクトにボタン 1 つで追加
- アバターごとに「入れる・入れない」を 1 つずつ選べるプリセット機能
- ダウンロードした更新版をポップアップでお知らせして、まとめパッケージと、使っているプロジェクトに入れる

---

## 目次

<div class="toc">
<a href="#env">1. 動作環境</a><br>
<a href="#install">2. 導入のしかた</a><br>
<a href="#usage">3. 使用方法</a><br>
<span class="tree">├ <a href="#usage-project">既存プロジェクトからまとめパッケージを作成</a></span><br>
<span class="tree">├ <a href="#usage-booth">ダウンロードした BOOTH 商品からまとめパッケージを作成</a></span><br>
<span class="tree">├ <a href="#usage-new">新しいプロジェクトで使う</a></span><br>
<span class="tree">├ <a href="#usage-import">「インポート」タブ</a></span><br>
<span class="tree">├ <a href="#usage-preset">プリセット作成</a></span><br>
<span class="tree">├ <a href="#usage-bundle">パッケージの一覧と設定</a></span><br>
<span class="tree">└ <a href="#usage-updates">更新版のポップアップ</a></span><br>
<a href="#trouble">4. 困ったとき</a><br>
<a href="#uninstall">5. アンインストール</a><br>
<a href="#terms">6. 利用規約</a><br>
<a href="#history">7. 更新履歴</a><br>
<a href="#english">8. English summary（英語の説明）</a>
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

- **迷ったら A** を選んでください。
- VCC でほかのツールも管理している人は、B だと更新も VCC でできます。

### A. .unitypackage で入れる

1. BOOTH でダウンロードした `PackageBundler_v1.0.1.zip` を解凍する
2. Unity でプロジェクトを開く
3. メニュー「Assets → Import Package → Custom Package...」を選ぶ
4. 解凍したフォルダの `PackageBundler_v1.0.1.unitypackage` を選んで「Import」

ファイルを Unity の「Project」ウィンドウにドラッグ＆ドロップしても入れられます。

### B. VCC（VRChat Creator Companion）で入れる

1. https://orcafox-tailandtide.github.io/package-bundler/ を開いて「Add to VCC」を押す
   （手動で追加するときの URL: `https://orcafox-tailandtide.github.io/package-bundler/index.json`。VCC の代わりに ALCOM を使っている人も、この URL で追加できます）
2. VCC の「Manage Project」で「Package Bundler」を追加する

A の方法で入れていた場合、`Assets/PackageBundler` は自動で取り除かれます。

### 開き方

メニュー「**Tools → Package Bundler**」から開きます。右上のボタンで、日本語／英語を切り替えられます。

---

<a id="usage"></a>

## 3. 使用方法

### はじめに

| 場面 | すること |
| --- | --- |
| 作る（いつものプロジェクト） | 入れたいものを一覧に登録する → 「まとめパッケージを作成」を押す |
| 使う（新しいプロジェクト） | できたまとめパッケージをインポートする（VCC 版は「インポート」タブから入れる） |

| 言葉 | 意味 |
| --- | --- |
| 一覧 | まとめパッケージに入れるもののリスト。変えるとすぐに保存され、Unity を閉じても残ります |
| まとめパッケージ | 「まとめパッケージを作成」を押すとできるファイル（`.unitypackage`） |
| 変更を保存 | 一覧の変更を、まとめパッケージのファイルに反映するボタン |

一覧への登録方法は 2 通りあります。どちらも「まとめる」タブで行い、混ぜて使っても OK です。

<a id="usage-project"></a>

### 既存プロジェクトからまとめパッケージを作成
新しいプロジェクトを、既存プロジェクトと同じツールなどがそろった状態から始めたいときに便利です。

#### ステップ 1　「このプロジェクトから追加」を押す

<img src="Packages/com.orcafox-tailandtide.package-bundler/Documentation~/img/10_project_step1.png" alt="「このプロジェクトから追加」" width="420">

既存プロジェクトで Package Bundler を開き、「**このプロジェクトから追加**」（1）を押します。

#### ステップ 2　入れるフォルダを選んで登録する

<img src="Packages/com.orcafox-tailandtide.package-bundler/Documentation~/img/11_project_pick.png" alt="フォルダを選ぶ画面" width="420">

1. まとめパッケージに入れたいフォルダにチェック（1）を入れる。迷ったら最初のままで OK です
2. パッケージ名（2）を確認する。迷ったらそのままで OK です
3. 「**登録する**」（3）を押す

- 初回は、名前とチェックが入るまで数分かかることがあります。その間は、上にバーが出ます。
- 衣装やアバターなど、3D モデルが入ったフォルダは、最初はオフになっています（ツールも入っているフォルダはオンです）。一緒に入れたいときはオンにしてください。
- パッケージ名には、元の `.unitypackage` が PC で見つかれば元の名前（右に「元の名前」と出ます）、見つからなければフォルダ名が入ります。番号以外を書き換えると、更新版のお知らせが出なくなります。
- **もとからあるファイルを自分で変えた場合**: 変えた状態のまま入ります。
- **自分で新しくファイルを足した場合**: 「元の名前」と出ているものには入りません。入れたいときは、足したファイルを `Assets` のすぐ下に作った別のフォルダに移して、そのフォルダも登録してください。
- **1 つのフォルダに、ほかの商品や自分で足したスクリプト・シェーダーも入っている場合**: フォルダごと、フォルダの名前で入ります。
- 別のプロジェクトから、名前が同じで中身が違うフォルダを登録すると、「名前 (2)」として追加します。前に登録したものは残ります。
- VCC で入れたツールは、ここには出ません。新しいプロジェクトでも VCC で入れてください。

<a id="usage-build"></a>

#### ステップ 3　まとめパッケージを作成する

<img src="Packages/com.orcafox-tailandtide.package-bundler/Documentation~/img/12_project_build.png" alt="まとめパッケージを作成" width="420">

※写真は、5 個登録した例です。保存先などの場所も例です。「更新版？」の行は[パッケージの一覧と設定](#usage-bundle)で説明します。作成する前に差し替えなくても大丈夫です。

1. 登録したものが一覧（1）に入ったことを確認する
2. 「このツール自身もまとめに入れる」（2）は、オンのままにする。新しいプロジェクトに、このツールも一緒に入ります（VCC 版では表示されません）
3. 設定（3）を確認する。変えたいときは「変更」を押す
   - **まとめの保存先**: できるまとめパッケージの場所とファイル名です。最初は「ドキュメント」の `UnityPackageBundler` フォルダに、`MyStarterBundle.unitypackage` という名前でできます
   - **更新版を探す場所**: BOOTH 商品をダウンロードするフォルダです。最初は「ダウンロード」です
4. 「**まとめパッケージを作成**」（4）を押す

- ボタンが「保存済み」になったら完成です。下の「保存先フォルダを開く」で、できたファイルの場所が開きます。
- 「保存中…」のバーが出ている間も Unity は使えます。再生すると保存は中止になるので、あとでもう一度押してください。

<a id="usage-booth"></a>

### ダウンロードした BOOTH 商品からまとめパッケージを作成

#### ステップ 1　ファイルをドラッグ＆ドロップする

<img src="Packages/com.orcafox-tailandtide.package-bundler/Documentation~/img/20_booth_step1.png" alt="追加エリア" width="420">

`.unitypackage` か BOOTH の `.zip` を、追加エリア（1）にドラッグ＆ドロップします。ウィンドウのどこにドロップしても OK です。クリックしてファイルを選ぶこともできます。

- BOOTH の zip は解凍しなくて OK です。中に `.unitypackage` が複数入っているときは、選ぶ画面が出ます。使うアバター用のものなど、必要なものにチェックを付けてください。
- 新しく追加したものは、一覧の一番上に入ります。
- 一覧にあるパッケージの別バージョンを入れると、差し替えるか聞かれます（「別のパッケージとして追加」も選べます）。
- lilToon や Modular Avatar など、**VCC で入れているものは登録しないでください**（二重に入ります）。

#### ステップ 2　まとめパッケージを作成する

「既存プロジェクトから」の[ステップ 3](#usage-build)と同じです。

<a id="usage-new"></a>

### 新しいプロジェクトで使う

#### 全部入れる場合（.unitypackage 版）

1. 新しいプロジェクトを Unity で開く
2. メニュー「Assets → Import Package → Custom Package...」を選ぶ
3. 「まとめの保存先」のファイル（最初の設定なら `MyStarterBundle.unitypackage`）を選んで「Import」

「このツール自身もまとめに入れる」がオンなら、Package Bundler も一緒に入ります。

#### 選んで入れる場合、または VCC 版の場合

1. 新しいプロジェクトに、Package Bundler だけを入れる（[2. 導入のしかた](#install)と同じ手順）
2. Package Bundler を開いて「インポート」タブを選ぶ
3. 全部入れるなら「『すべて』でインポート」を押す。選んで入れるなら[プリセット](#usage-preset)を作る

一覧とプリセットは PC に保存されるので、同じ PC なら、どのプロジェクトでも同じものが出ます。

#### 自分の別の PC で使う場合

まとめパッケージのファイルを持っていって、「全部入れる場合」と同じ手順でインポートします。

- 一覧とプリセットは移せません。そのため、「インポート」タブで選んで入れることはできません。
- VCC 版で作ったまとめパッケージには、Package Bundler は入っていません。別の PC でも使いたいときは、VCC で追加してください。

<a id="usage-import"></a>

### 「インポート」タブ
一覧のパッケージを、開いているプロジェクトに入れるタブです。

<img src="Packages/com.orcafox-tailandtide.package-bundler/Documentation~/img/02_import_all.png" alt="「インポート」タブ" width="420">

| 番号 | 名前 | できること |
| --- | --- | --- |
| 1 | プリセット | 使うプリセットを選びます |
| 2 | ＋ ／ 名前変更 ／ × | プリセットを作る／名前を変える／削除する |
| 3 | 個数 | 入れるパッケージの数 |
| 4 | チェックの一覧 | 入れるパッケージ |
| 5 | インポート前に中身の確認画面を出す | オンにすると、ファイル単位でチェックを外せます（最初はオン） |
| 6 | 「○○」でインポート | チェックしたパッケージを入れます |

- 「**すべて**」は全部入るプリセットなので、チェックや名前は変えられません。選んで入れたいときは、＋ で自分用の[プリセット](#usage-preset)を作ってください。
- （5）がオンのときは、ボタンを押すと Unity の確認画面が出ます。そこで「Import」を押すと入ります。完了のお知らせは出ないので、「Project」ウィンドウで入ったか確認してください。
- 選んだプリセットは、プロジェクトごとに記憶されます。
- **すでに入っている同じファイルは上書きされます。** 元に戻す機能はないので、大事なプロジェクトは先にバックアップしてください。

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

1. プリセットが「マヌカ用」になっていること（1）を確認する
2. 入れないもののチェックを外す（2）。「全部オン」「全部オフ」でまとめて切り替えることもできます
3. 「**『マヌカ用』でインポート**」（3）を押す

チェックの変更は自動で保存されます。パッケージを更新版に差し替えても、プリセットはそのまま使えます。

<a id="usage-bundle"></a>

### パッケージの一覧と設定

<img src="Packages/com.orcafox-tailandtide.package-bundler/Documentation~/img/30_list.png" alt="パッケージの一覧と設定" width="420">

| 番号 | 名前 | できること |
| --- | --- | --- |
| 1 | ≡ | ドラッグで並び順を変えます |
| 2 | チェックボックス | まとめパッケージに入れるかどうか。外すと「インポート」タブにも出なくなります |
| 3 | 差し替え | 別のファイル（更新版など）に入れ替えます |
| 4 | × | 一覧から外します。保存するまでは「元に戻す」で戻せます |
| 5 | 更新版のお知らせ | 新しいバージョンが見つかると出ます。「これに差し替え」で入れ替えます |
| 6 | 設定 | まとめの保存先、更新版を探す場所、起動時の更新の確認を設定します |

- 追加したばかりで、開いているプロジェクトに入っていないものは、「差し替え」の場所が「インポート」になります。押すとそのまま入れられて、入ったあとは「差し替え」に変わります。
- 2 つのパッケージに同じファイルが入っていたら、上にある方の中身が使われます（例: 同じシェーダーを同梱しているツールなど）。優先したいものは ≡ で上に移してください。
- 登録した `.unitypackage` を移動したり消したりすると、「ファイルが見つかりません」と出ます。「参照先を変更」で、今ある場所を選び直してください。

<a id="update-search"></a>

#### 更新版の探し方

- 更新版は、BOOTH から自分でダウンロードしてください。ツールが探すのは、PC にダウンロード済みのファイルです。
- 「更新版を探す場所」の 4 階層下のフォルダまでと、一覧のパッケージと同じフォルダを探します。zip の中も探します。
- ファイル名が同じで番号が大きく（例: `lilToon_1.8.3` → `lilToon_1.9.0`）、中身も同じ商品だと判断できたものを更新版とみなします。
- **判定は外れることがあります。** 番号だけが違う別の商品が出たり、中のファイルが大きく作り直された更新版が出なかったりします。入れる前に名前を確認してください。

<a id="usage-updates"></a>

### 更新版のポップアップ
ダウンロードした更新版があると、Unity の起動後や、Package Bundler を開いたときに出ます。

#### ステップ 1　まとめパッケージの中身を更新する

<img src="Packages/com.orcafox-tailandtide.package-bundler/Documentation~/img/40_popup_bundle.png" alt="まとめパッケージの更新を確認するポップアップ" width="320">

いらないもののチェックを外して「**○ 個を更新**」を押します。オレンジの文字が、新しいバージョンです。

#### ステップ 2　プロジェクトにインポートする

<img src="Packages/com.orcafox-tailandtide.package-bundler/Documentation~/img/41_popup_import.png" alt="プロジェクトへのインポートを確認するポップアップ" width="320">

まとめパッケージの保存が終わると、続けて出ます。いらないもののチェックを外して「**○ 個をインポート**」を押します。

- まとめパッケージがもう最新なら、ステップ 2 だけが出ます。
- 更新しないときは × で閉じてください。メニューから Package Bundler を開くと、もう一度出ます。
- 起動時に出したくないときは「起動時に更新を確認する」をオフにしてください。
- 選んでいるプリセットでオフのものと、VCC で入れたものは、ステップ 2 には出ません。
- 入っているバージョンが分からなかったものは、「どちらが新しいか分からないもの」にチェックなしで出ます。
- 自分で書き換えたファイルも、更新版の中身で上書きされます。残したいときは、「インポート」タブの「インポート前に中身の確認画面を出す」をオンにして、そのファイルのチェックを外してください。
- 更新版でなくなったファイルは、プロジェクトに残ります。

#### このツール自身の更新

新しいバージョンが出ると、画面の上に「新しいver.○○ があります」と出ます（VCC 版は、VCC で更新してください）。

1. 「**BOOTH を開く**」を押して、zip を「更新版を探す場所」にダウンロードする
2. Unity に戻ると、ボタンが「**インポート**」に変わるので押す（解凍しなくて OK です）

※確認のため、GitHub（このツールの公開場所）に、Unity の起動ごとに 1 回だけ問い合わせます。プロジェクトなどの情報は送りません。

---

<a id="trouble"></a>

## 4. 困ったとき
**メニューに「Tools → Package Bundler」が出ない**
Unity のメニュー「Window → General → Console」を開いて、赤いエラーがないか確認してください。ほかのツールのエラーが原因のこともあります。

**更新版のお知らせやポップアップが出ない**
[更新版の探し方](#update-search)に合っているか確認してください。見つからないときは「差し替え」で手動で入れ替えられます。ポップアップは、「起動時に更新を確認する」がオフのとき、まとめパッケージをまだ作っていないとき、「変更を保存」を押していない変更があるときは出ません。

**別の商品が「更新版」として出る**
名前が番号だけ違い、同じファイルをたくさん同梱している商品で起きることがあります。ポップアップではチェックを外してください。

**メニューに Package Bundler が 2 つ出る**
VCC 版が入っているプロジェクトに、.unitypackage 版（またはそれを含むまとめパッケージ）を入れると起きます。`Assets/PackageBundler` フォルダを削除してください。

**「パッケージが途中で切れているか、壊れています」と出る**
ダウンロードが途中で止まったファイルなどで出ます。一緒に出る名前のファイルをダウンロードし直して、「差し替え」で入れ替えてください。前に作ったまとめパッケージは、そのまま残っています。

**「ファイルが見つかりません」と出る**
登録したファイルを移動・削除しています。「参照先を変更」で選び直すか、× で外してください。

**直らないとき**
[BOOTH の商品ページ](https://tail-and-tide.booth.pm/items/9196401)から、メッセージで連絡してください。Console に赤いエラーが出ていれば、その文も送ってください。

---

<a id="uninstall"></a>

## 5. アンインストール
- **.unitypackage 版**: `Assets/PackageBundler` フォルダを削除します。
- **VCC 版**: VCC の「Manage Project」で Package Bundler を外します。

作ったまとめパッケージと、一覧・プリセットは PC に残ります。一覧・プリセットも消したいときは、エクスプローラーで `%LOCALAPPDATA%\UnityPackageBundler` を開いて、フォルダごと削除してください（「ドキュメント」にある同じ名前のフォルダは、まとめパッケージの保存先です）。

---

<a id="terms"></a>

## 6. 利用規約
- **再配布禁止**（一部だけの配布や、ほかの商品への同梱も含みます）
- **商用利用禁止**（このツールを使って作ったアバターや衣装を販売するのは OK です）
- **作ったまとめパッケージをほかの人に渡すのは禁止**（自分の別の PC で使うのは OK です）
- まとめパッケージに入れた商品の規約をよく読み、順守してください。

### 開発について

このツールの開発には、Anthropic の AI「Claude」を使用しています。

---

<a id="history"></a>

## 7. 更新履歴
- **1.0.1**　不具合を修正
  - 途中で切れたり壊れたりしたパッケージがあると、中身の欠けたまとめパッケージができる
  - 「このプロジェクトから追加」で、名前が同じ別のパッケージが上書きされる
  - 「このプロジェクトから追加」で、複数の商品や自分のスクリプトが入ったフォルダの一部しか入らない
  - 保存先を変えたあと、まだ保存していないのに「保存済み」と出る
  - 選ぶ画面を開いている間に追加したものや、差し替えたものが、一覧から消える
  - プリセットで一部だけ入れるとき、ほかのパッケージと共通のファイルが古い中身に戻る
  - そのほか、更新版の判定や表示などの細かい不具合
- **1.0.0**
  - 更新版をポップアップで知らせて、まとめパッケージとプロジェクトに入れられるように
  - 新しく追加したものを、一覧からそのままインポートできるように（一覧の一番上に入ります）
  - まとめパッケージの保存中も Unity を使えるように
  - このツール自身の新しいバージョンをお知らせするように
  - 更新版の判定を改善し、文字化けや、zip の中の同じ名前のパッケージが消える不具合を修正
- **0.0.1**　更新版のお知らせと「このプロジェクトから追加」を改善、表示の不具合を修正
- **0.0.0**　初版

---

<a id="english"></a>

## 8. English summary（英語の説明）
**Package Bundler** makes one *bundle package* from the tools in an existing project or from the BOOTH packages you downloaded, and lets you import it into a new project with one click. Presets let you choose what to import for each avatar.

- **Requirements**: Unity 2022.3.22f1 (VRChat), Windows recommended.
- **Install** (choose one): import `PackageBundler_v1.0.1.unitypackage` via *Assets → Import Package → Custom Package...*, or add `https://orcafox-tailandtide.github.io/package-bundler/index.json` to VCC / ALCOM. Installing the VCC version removes the old `Assets/PackageBundler` folder.
- **Open**: *Tools → Package Bundler*. Switch the language with the toggle at the top right.
- **Bundle tab**: drop packages (or BOOTH .zip files as they are) anywhere in the window, drag ≡ to reorder (higher entries win when files overlap), replace or remove them (*Undo* is available until you save), and press *Build bundle* / *Save changes*. *Add from this project* registers tools already in the open project (found original packages keep their names). A folder that also holds other products or your own scripts is added as a whole, under the folder name. Newer versions found next to your packages or in the update search folder are shown with a *Replace* button. Detection compares names and contents and can be wrong, so check the name before replacing. New packages go to the top of the list, and a package that is not in the open project yet shows *Import* once instead of *Replace*. The bundle is saved in the background.
- **Update popups**: after Unity starts, the tool checks for downloaded updates in the background. It first offers to update the bundle, then to import the updated packages into the open project. Packages turned off in the selected preset are not listed, and packages whose installed version can't be determined are listed unchecked. No popup appears before you build the bundle or while the list has unsaved changes. Turn off *Check for updates at startup* to stop the popups at startup; opening the tool from the menu still checks.
- **Updating this tool**: when a new version is out, a band at the top opens BOOTH. Download the zip into the update search folder and the button becomes *Import*. The tool asks GitHub for the latest version number once per Unity session, when its window is first opened, and sends no project or package information.
- **New project**: import the bundle file via *Assets → Import Package → Custom Package...* (this tool is included by default). With the VCC version, add Package Bundler in VCC and use the Import tab. The list and presets are saved per PC, not per project.
- **Import tab**: pick or create a preset, check the packages to include (changes are saved automatically), and press *Import*. Files already in the project are overwritten, and there is no undo. The chosen preset is remembered per project.
- **Uninstall**: delete `Assets/PackageBundler`, or remove the package in VCC. The bundle, and the list and presets in `%LOCALAPPDATA%\UnityPackageBundler`, remain.
- **Terms**: redistribution is prohibited. Commercial use is prohibited (selling avatars or outfits you made with this tool is OK). Giving a bundle you made to other people is prohibited (using it on your own other PCs is OK). Read and follow the terms of the products you put in it.
- **Contact**: send a message from the [BOOTH product page](https://tail-and-tide.booth.pm/items/9196401).
- **Development**: this tool was developed with the help of Claude, an AI by Anthropic.

---

Package Bundler　Author: OrcaFox（Tail＆Tide）
