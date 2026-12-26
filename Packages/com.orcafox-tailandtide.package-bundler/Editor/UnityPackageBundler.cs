// =============================================================================
//  Package Bundler  -  いつも入れる .unitypackage を 1 つにまとめるエディタ拡張
//                      Bundle the .unitypackage files you always import into one.
// -----------------------------------------------------------------------------
//  置き場所 : Editor フォルダの中（PopTool.uss と同じフォルダ）
//  開き方   : メニュー Tools > Package Bundler
// =============================================================================

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using AtlasPopulationMode = UnityEngine.TextCore.Text.AtlasPopulationMode;   // TextElement の名前がぶつかるので、必要な型だけ使う
using FontAsset = UnityEngine.TextCore.Text.FontAsset;
using UnityEngine.UIElements;

namespace PackageBundlerTool
{
    // ================================================================== 言語
    public enum PopLang { Ja = 0, En = 1 }

    public class PopL10n
    {
        const string PrefKey = "PopTool.Lang";

        public static PopLang Current
        {
            get
            {
                // EditorPrefs は裏の処理からは読めないので、最後に読んだ値を使う
                if (System.Threading.Thread.CurrentThread.ManagedThreadId == mainThread) last = (PopLang)EditorPrefs.GetInt(PrefKey, (int)PopLang.Ja);
                return last;
            }
            set { EditorPrefs.SetInt(PrefKey, (int)value); last = value; }
        }
        static int mainThread;
        static volatile PopLang last = PopLang.Ja;

        [InitializeOnLoadMethod]
        static void Init()
        {
            mainThread = System.Threading.Thread.CurrentThread.ManagedThreadId;
            last = Current;
        }

        readonly Dictionary<string, string[]> table;
        readonly List<(TextElement el, string key)> texts = new List<(TextElement, string)>();
        readonly List<(VisualElement el, string key)> tooltips = new List<(VisualElement, string)>();

        public PopL10n(Dictionary<string, string[]> table) { this.table = table; }

        public string Tr(string key)
        {
            string[] v;
            return table.TryGetValue(key, out v) ? v[(int)Current] : key;
        }

        public T Text<T>(T el, string key) where T : TextElement
        {
            texts.Add((el, key));
            el.text = Tr(key);
            return el;
        }

        public T Tip<T>(T el, string key) where T : VisualElement
        {
            tooltips.Add((el, key));
            el.tooltip = Tr(key);
            return el;
        }

        public void Apply()
        {
            foreach (var (el, key) in texts) el.text = Tr(key);
            foreach (var (el, key) in tooltips) el.tooltip = Tr(key);
        }
    }

    internal static class Txt
    {
        public static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
        {
            // ---- 画面
            ["title"]          = new[] { "Package Bundler", "Package Bundler" },
            ["subtitle"]       = new[] { "いつものパッケージを 1 つにまとめる", "Bundle your go-to packages into one" },
            ["tab_build"]      = new[] { "まとめる", "Bundle" },
            ["tab_import"]     = new[] { "インポート", "Import" },
            ["tip_tab_build"]  = new[] { "いつも入れるパッケージを並べて、1 つのパッケージにまとめます", "List the packages you always use and bundle them into one" },
            ["tip_tab_import"] = new[] { "アバターごとに入れる中身をプリセットで選んで、このプロジェクトにインポートします", "Pick contents per avatar with presets and import them into this project" },
            ["sec_packages"]   = new[] { "パッケージ", "Packages" },
            ["sec_settings"]   = new[] { "設定", "Settings" },
            ["sec_preset_make"]= new[] { "プリセット作成", "Create presets" },

            // まとめる
            ["drop_big"]       = new[] { "ここに .unitypackage か .zip をドラッグ＆ドロップ\nクリックしてファイルを選ぶこともできます", "Drag & drop .unitypackage or .zip files here\nor click to choose a file" },
            ["drop_compact"]   = new[] { "＋ .unitypackage / .zip をドロップ または クリックで追加", "+ Drop .unitypackage / .zip or click to add" },
            ["tip_drop"]       = new[] { "ウィンドウのどこにドロップしても追加できます（BOOTH の zip のままでも OK）。更新版を入れると、差し替えるか聞きます。",
                                         "Drop anywhere in the window to add (BOOTH zip files work too). Dropping a newer version offers to replace the old one." },
            ["missing_suffix"] = new[] { "（ファイルが見つかりません）", " (file not found)" },
            ["newer_label"]    = new[] { "更新版？ {0}", "Newer version? {0}" },
            ["btn_use_newer"]  = new[] { "これに差し替え", "Replace" },
            ["btn_replace"]    = new[] { "差し替え", "Replace" },
            ["tip_enabled"]    = new[] { "まとめに入れる", "Include in the bundle" },
            ["btn_import_one"] = new[] { "インポート", "Import" },
            ["tip_import_one"] = new[] { "開いているプロジェクトにインポート", "Import into the open project" },
            ["tip_replace"]    = new[] { "別のファイルに差し替え", "Replace with another file" },
            ["tip_remove"]     = new[] { "一覧から外す", "Remove from the list" },
            ["btn_build_new"]  = new[] { "まとめパッケージを作成", "Build bundle" },
            ["btn_build_save"] = new[] { "変更を保存", "Save changes" },
            // このツール自身の更新
            ["self_new"]       = new[] { "新しいver.{0} があります", "Version {0} is available" },
            ["self_new_vcc"]   = new[] { "新しいver.{0} があります。VCC で更新してください。", "Version {0} is available. Update it in VCC." },
            ["self_open"]      = new[] { "BOOTH を開く", "Open BOOTH" },
            ["self_import"]    = new[] { "インポート", "Import" },
            ["tip_self_open"]  = new[] { "zip を「更新版を探す場所」にダウンロードすると、解凍しなくてもここからインポートできます", "Download the zip into the folder searched for newer versions, then import it from here without extracting" },
            ["job_save"]       = new[] { "保存中…", "Saving…" },
            ["job_import"]     = new[] { "準備中…", "Preparing…" },
            ["btn_build_done"] = new[] { "保存済み", "Saved" },
            ["tip_drag"]       = new[] { "ドラッグで並べ替え", "Drag to reorder" },
            ["btn_undo_remove"] = new[] { "元に戻す", "Undo" },
            ["tip_undo_remove"] = new[] { "一覧から外す前に戻します。「変更を保存」を押すと外したものは消えます。", "Put it back. Removed items are cleared when you save changes." },
            ["drop_overlay"]   = new[] { "＋ 離して追加", "+ Release to add" },
            ["scan_overlay"]   = new[] { "更新版を探しています…", "Looking for newer versions…" },
            ["scan_note"]      = new[] { "見つかったパッケージには「更新版？」が出ます", "Packages with a newer version will show \"Newer version?\"" },
            ["btn_relocate"]   = new[] { "参照先を変更", "Relink" },
            ["tip_relocate"]   = new[] { "見つからないファイルの参照先を選び直します", "Choose where the missing file is now" },
            ["import_count"]   = new[] { "{0} 個中 {1} 個を入れる", "{1} of {0} packages will be imported" },
            ["badge_done"]     = new[] { "できた！", "Done!" },
            ["st_no_output"]   = new[] { "「まとめる」タブの設定で保存先を決めてください", "Set the output path in the settings on the Bundle tab" },
            ["btn_reveal"]     = new[] { "保存先フォルダを開く", "Open output folder" },

            // 更新版のお知らせ（① まとめパッケージに入れる ② プロジェクトに入れる）
            ["bup_msg"]        = new[] { "まとめパッケージの中身を更新しますか？", "Update the packages in your bundle?" },
            ["bup_sec"]        = new[] { "見つかった更新版", "Newer versions found" },
            ["bup_yes"]        = new[] { "{0} 個を更新", "Update {0}" },
            ["upd_msg"]        = new[] { "このプロジェクトに、更新版をインポートしますか？", "Import the newer versions into this project?" },
            ["upd_preset"]     = new[] { "プリセット: {0}", "Preset: {0}" },
            ["upd_sec"]        = new[] { "更新版があるもの", "Updates" },
            ["upd_modified"]   = new[] { "元のver.から変わっているファイル {0} 個も上書きします", "Also overwrites {0} file(s) changed from the original" },
            ["upd_differs"]    = new[] { "中身が違うファイル {0} 個を上書きします", "Overwrites {0} file(s) that differ" },
            ["upd_none"]       = new[] { "このプロジェクトに入れる更新版はありません。", "There is nothing to update in this project." },
            ["upd_close"]      = new[] { "閉じる", "Close" },
            ["upd_unknown_sec"] = new[] { "どちらが新しいか分からないもの", "Can't tell which is newer" },
            ["upd_unknown_msg"] = new[] { "まとめパッケージと中身が違いますが、入っているver.が分かりませんでした。入れたいものだけチェックしてください。", "The contents differ from the bundle, but the installed version is unknown. Check only the ones you want to import." },
            ["upd_failed"]     = new[] { "読み込めなかったので確認していません:\n{0}", "Could not be read, so not checked:\n{0}" },
            ["upd_error"]      = new[] { "確認に失敗しました。\n{0}", "The check failed.\n{0}" },
            ["upd_btn"]        = new[] { "{0} 個をインポート", "Import {0}" },
            ["toggle_notify"]  = new[] { "起動時に更新を確認する", "Check for updates at startup" },
            ["upd_btn_wait"]   = new[] { "確認しています…", "Checking…" },
            ["upd_wait"]       = new[] { "このプロジェクトに入れる更新版があるか確認しています。", "Checking for updates for this project." },
            ["upd_ph_read"]    = new[] { "まとめパッケージの中身を読んでいます…", "Reading the bundle…" },
            ["upd_ph_project"] = new[] { "プロジェクトの中身と比べています…", "Comparing with this project…" },
            ["upd_ph_find"]    = new[] { "ほかのver.を探しています…", "Looking for other versions…" },
            ["upd_ph_versions"] = new[] { "ほかのver.と比べています…", "Comparing with other versions…" },

            // プリセット
            ["lbl_preset"]     = new[] { "プリセット", "Preset" },
            ["preset_all"]     = new[] { "すべて", "All" },
            ["tip_preset_add"] = new[] { "新しいプリセットを作る（今のチェックをコピー）", "New preset (copies the current checks)" },
            ["btn_rename"]     = new[] { "名前変更", "Rename" },
            ["tip_preset_del"] = new[] { "このプリセットを削除", "Delete this preset" },
            ["hint_all"]       = new[] { "「すべて」は全部入ります。＋ で自分用のプリセットを作れます。", "\"All\" imports everything. Press + to make your own preset." },
            ["hint_autosave"]  = new[] { "チェックの変更は「{0}」に自動で保存されます。", "Changes are saved to \"{0}\" automatically." },
            ["lbl_new_name"]   = new[] { "新しいプリセットの名前", "New preset name" },
            ["lbl_rename"]     = new[] { "プリセットの名前", "Preset name" },
            ["btn_ok"]         = new[] { "決定", "OK" },
            ["btn_cancel"]     = new[] { "やめる", "Cancel" },
            ["btn_all_on"]     = new[] { "全部オン", "All on" },
            ["btn_all_off"]    = new[] { "全部オフ", "All off" },
            ["no_enabled"]     = new[] { "パッケージがありません。「まとめる」タブで追加してください。", "No packages yet. Add some in the Bundle tab." },
            ["btn_import"]     = new[] { "「{0}」でインポート（{1} 個）", "Import with \"{0}\" ({1})" },

            // 設定
            ["lbl_output"]     = new[] { "まとめの保存先", "Bundle output" },
            ["lbl_watch"]      = new[] { "更新版を探す場所", "Update search folder" },
            ["not_set"]        = new[] { "（未設定）", "(not set)" },
            ["btn_change"]     = new[] { "変更", "Change" },
            ["toggle_self"]    = new[] { "このツール自身もまとめに入れる", "Include this tool in the bundle" },
            ["toggle_interactive"] = new[] { "インポート前に中身の確認画面を出す", "Show the contents dialog before importing" },

            // ---- ダイアログ
            ["dlg_title"]      = new[] { "Package Bundler", "Package Bundler" },
            ["dlg_ok"]         = new[] { "OK", "OK" },
            ["dlg_cancel"]     = new[] { "キャンセル", "Cancel" },
            ["dlg_btn_remove"] = new[] { "外す", "Remove" },
            ["dlg_dup"]        = new[] { "そのパッケージはもう一覧にあります。", "That package is already in the list." },
            ["dlg_no_live"]    = new[] { "入れるものがないので、まとめパッケージは作り直していません（前に保存した中身のままです）。", "There is nothing to bundle, so the bundle file was not rebuilt. It still has its previous contents." },
            ["dlg_self_add"]   = new[] { "まとめパッケージ自身は一覧に追加できません。", "The bundle itself can't be added to the list." },
            ["dlg_other_ver"]  = new[] { "「{0}」は\n「{1}」の別バージョンのようです。\n差し替えますか？", "\"{0}\" looks like another version of\n\"{1}\".\nReplace it?" },
            ["dlg_btn_replace"]= new[] { "差し替える", "Replace" },
            ["dlg_btn_add_sep"]= new[] { "別のパッケージとして追加", "Add as a separate package" },
            ["dlg_missing"]    = new[] { "見つからないファイルがあります。差し替えるか一覧から外してください。\n\n{0}", "Some files are missing. Replace them or remove them from the list.\n\n{0}" },
            ["dlg_out_in_list"]= new[] { "保存先と同じファイルが一覧に入っています。外してから作成してください。", "The output file is in the list. Remove it before building." },
            ["dlg_build_fail"] = new[] { "作成に失敗しました。\n{0}", "Build failed.\n{0}" },
            ["dlg_outdated"]   = new[] { "まとめパッケージが最新ではありません。", "The bundle is not up to date." },
            ["dlg_btn_rebuild"]= new[] { "作り直してからインポート", "Rebuild, then import" },
            ["dlg_btn_anyway"] = new[] { "このままインポート", "Import as is" },
            ["dlg_preset_del"] = new[] { "プリセット「{0}」を削除しますか？", "Delete the preset \"{0}\"?" },
            ["dlg_name_dup"]   = new[] { "同じ名前のプリセットがあります。別の名前にしてください。", "A preset with that name already exists." },
            ["dlg_btn_delete"] = new[] { "削除", "Delete" },
            ["pick_package"]   = new[] { ".unitypackage または .zip を選択", "Select a .unitypackage or .zip" },
            ["zip_none"]       = new[] { "「{0}」の中に .unitypackage が見つかりませんでした。", "No .unitypackage was found in \"{0}\"." },
            ["zip_fail"]       = new[] { "「{0}」を開けませんでした。\n{1}", "Could not open \"{0}\".\n{1}" },
            ["zip_pick_title"] = new[] { "登録するパッケージを選ぶ", "Choose packages to add" },
            ["zip_pick_msg"]   = new[] { "「{0}」には複数の .unitypackage が入っています。登録するものにチェックを付けてください。", "\"{0}\" contains several .unitypackage files. Check the ones to add." },
            ["zip_pick_one"]   = new[] { "「{0}」には複数の .unitypackage が入っています。使うものを 1 つ選んでください。", "\"{0}\" contains several .unitypackage files. Choose one to use." },
            ["btn_add"]        = new[] { "登録する", "Add" },
            ["btn_from_project"] = new[] { "このプロジェクトから追加", "Add from this project" },
            ["tip_from_project"] = new[] { "このプロジェクトの Assets に入っているツールなどを選んで、パッケージにして一覧に登録します。", "Pick tools and other folders in this project's Assets, export them as packages and add them to the list." },
            ["note_from_project"] = new[] { "※初回は数分かかることがあります", "*The first time may take a few minutes" },
            ["proj_title"]     = new[] { "このプロジェクトから追加", "Add from this project" },
            ["proj_msg"]       = new[] { "登録するフォルダにチェックを付けてください。3D モデルが入っているフォルダ（アバター・衣装・髪型・アクセサリーなど）は、最初はチェックが外れています（ツールも入っているフォルダは付いています）。", "Check the folders to add. Folders containing 3D models (avatars, outfits, hair, accessories) start unchecked, unless they also contain a tool." },
            ["proj_note"]      = new[] { "※ VCC で入れたツール（Packages フォルダ）は対象外です。VCC で入れ直してください。", "Tools installed with VCC (the Packages folder) are not listed. Add them again with VCC." },
            ["proj_none"]      = new[] { "追加できるフォルダが Assets にありません。", "There are no folders in Assets to add." },
            ["proj_kind_model"] = new[] { "モデル入り", "Has models" },
            ["proj_kind_code"] = new[] { "ツール・シェーダー", "Tool / shader" },
            ["proj_kind_anim"] = new[] { "アニメ・設定", "Animation / settings" },
            ["proj_kind_other"] = new[] { "その他", "Other" },
            ["proj_exporting"] = new[] { "パッケージにしています: {0}", "Exporting: {0}" },
            ["proj_comparing"] = new[] { "一覧のパッケージと中身を比べています: {0}", "Comparing with the list: {0}" },
            ["proj_skipped"]   = new[] { "次のフォルダは、同じ中身のパッケージがすでに一覧にあるので追加しませんでした。\n\n{0}", "These folders were not added because a package with the same contents is already in the list.\n\n{0}" },
            ["proj_other_ver"] = new[] { "「{0}」は「{1}」と中身の一部が違います（別のバージョンかもしれません）。\nどうしますか？", "\"{0}\" differs in part from \"{1}\" (it may be another version).\nWhat would you like to do?" },
            ["proj_btn_skip"]  = new[] { "追加しない", "Don't add" },
            ["proj_col_folder"] = new[] { "フォルダ", "Folder" },
            ["proj_status_list"] = new[] { "元のファイルを探しています…（探す場所のフォルダを確認中。名前とチェックは、探し終わると自動で入ります）", "Looking for original files… (checking the search folder; names and checks are filled in when done)" },
            ["proj_searching_head"] = new[] { "元のファイルを探しています。終わるとパッケージ名とチェックが自動で入ります。", "Looking for original files. Package names and checks are filled in when done." },
            ["proj_eta"]       = new[] { "完了まで あと約 {0}", "About {0} left" },
            ["proj_eta_calc"]  = new[] { "完了までの時間を計算しています…", "Estimating time left…" },
            ["proj_eta_soon"]  = new[] { "まもなく完了します", "Almost done" },
            ["proj_eta_list"]  = new[] { "探す場所のフォルダを確認しています…（数秒〜数十秒）", "Checking the search folder… (a few seconds to tens of seconds)" },
            ["proj_row_wait"]  = new[] { "探し中…", "Searching…" },
            ["proj_wait"]      = new[] { "元のファイルを探しています…", "Looking for original files…" },
            ["proj_col_name"]  = new[] { "パッケージ名", "Package name" },
            ["tip_proj_name"]  = new[] { "書き出すパッケージの名前です。元のファイルの名前（例: lilToon_1.8.3）にしておくと、更新版のお知らせが届きます。", "Name of the exported package. Using the original file name (e.g. lilToon_1.8.3) lets update notices work." },
            ["proj_auto"]      = new[] { "元の名前", "Original" },
            ["proj_from"]      = new[] { "見つかった元のファイル:\n{0}", "Original file found:\n{0}" },
            ["proj_status_none"] = new[] { "「更新版を探す場所」が未設定なので、元のファイル名は探しません。", "No update search folder is set, so original file names are not looked up." },
            ["proj_status_run"] = new[] { "元のファイルを探しています… {0} / {1}（{2}）", "Looking for original files… {0} / {1} ({2})" },
            ["proj_status_done"] = new[] { "元のファイル探し完了: {0} 個を {1} で確認（新しく読んだのは {2} 個・{3}。次回は増えた分だけ読みます）", "Original file search done: checked {0} files in {1} (newly read {2}, {3}; next time only new files are read)" },
            ["pick_output"]    = new[] { "まとめパッケージの保存先", "Bundle output path" },
            ["pick_watch"]     = new[] { "更新版を探すフォルダ（ダウンロードフォルダなど）", "Folder to search for updates (e.g. Downloads)" },

            // ---- 進捗・ログ
            ["prog_scan"]      = new[] { "中身を確認中: {0}", "Scanning: {0}" },
            ["prog_write"]     = new[] { "書き出し中: {0}", "Writing: {0}" },
            ["log_done"]       = new[] { "{0} 作成しました（パッケージ {1} 個 → アセット {2} 件（フォルダ含む）、{3:0.0} MB）", "{0} Built ({1} packages -> {2} assets incl. folders, {3:0.0} MB)" },
            ["log_override"]   = new[] { "・{0} の {1} 件を {2} の内容で上書き", "- {1} item(s) from {0} overwritten by {2}" },
            ["log_conflict"]   = new[] { "注意: 同じ場所に別々のファイルがあります（{0} 件）。インポート時に片方の名前が変わることがあります:", "Note: {0} path(s) hold different files. One of them may be renamed on import:" },
            ["log_more"]       = new[] { "    …ほか {0} 件", "    ...and {0} more" },
            ["log_self"]       = new[] { "・Package Bundler 本体も同梱しました", "- Package Bundler itself was included" },
            ["warn_self_skip"] = new[] { "ツール本体の場所がわからなかったため、同梱をスキップしました。", "Couldn't locate this tool's files, so it was not included." },
            ["warn_cfg_load"]  = new[] { "設定の読み込みに失敗しました: {0}", "Failed to load settings: {0}" },
            ["warn_cfg_save"]  = new[] { "設定の保存に失敗しました: {0}", "Failed to save settings: {0}" },
            ["err_truncated"]  = new[] { "パッケージが途中で切れているか、壊れています。ダウンロードし直してください", "The package is truncated or damaged. Please download it again" },
            ["err_entry_big"]  = new[] { "エントリが大きすぎます", "An entry is too large" },
            ["err_name_long"]  = new[] { "パス名が長すぎます: {0}", "Path is too long: {0}" },
            ["err_file_big"]   = new[] { "ファイルが大きすぎます: {0}", "File is too large: {0}" },
        };

        public static string Tr(string key)
        {
            string[] v;
            return T.TryGetValue(key, out v) ? v[(int)PopL10n.Current] : key;
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(Tr(key), args);
        }
    }

    // ================================================================== 設定
    [Serializable]
    public class BundlerSource
    {
        public string id = "";      // 差し替えても変わらない識別子（プリセット用）
        public string path = "";
        public bool enabled = true; // まとめパッケージに入れるか
        public bool removed;        // ×で外した（保存するまでは「元に戻す」で戻せる）
        public string origin = "";  // zip から取り出したときの元の zip（更新版を探す場所に使う）
        public bool fresh;          // 追加してから、まだどのプロジェクトにもインポートしていない
        public bool Live { get { return enabled && !removed; } }
    }

    [Serializable]
    public class ImportPreset
    {
        public string id = "";
        public string name = "";
        public List<string> off = new List<string>(); // インポートしない BundlerSource.id
    }

    [Serializable]
    public class BundlerConfig
    {
        public List<BundlerSource> sources = new List<BundlerSource>();
        public List<ImportPreset> presets = new List<ImportPreset>();
        public string outputPath = "";
        public string watchFolder = "";
        public bool includeSelf = true;
        public string lastBuildSignature = "";
        public string lastBuildOutput = "";   // 前回保存した場所（空は v1.0.0 までの記録で、今の保存先とみなす）
        public string bundledSelf = "";   // まとめパッケージに入れた、このツール自身の版
    }

    public static class BundlerConfigStore
    {
        public static string ConfigPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "UnityPackageBundler", "config.json");
            }
        }

        public static BundlerConfig Load()
        {
            // 読めないときは 1 つ前の内容を使う（一覧が空になって、そのまま上書きされるのを防ぐ）
            foreach (var path in new[] { ConfigPath, ConfigPath + ".bak" })
            try
            {
                if (File.Exists(path))
                {
                    var c = JsonUtility.FromJson<BundlerConfig>(File.ReadAllText(path, Encoding.UTF8));
                    if (c != null)
                    {
                        if (c.sources == null) c.sources = new List<BundlerSource>();
                        if (c.presets == null) c.presets = new List<ImportPreset>();
                        foreach (var s in c.sources)
                            if (string.IsNullOrEmpty(s.id)) s.id = Guid.NewGuid().ToString("N");
                        foreach (var p in c.presets)
                        {
                            if (p.off == null) p.off = new List<string>();
                            if (string.IsNullOrEmpty(p.id)) p.id = Guid.NewGuid().ToString("N");
                        }
                        return c;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PackageBundler] " + Txt.F("warn_cfg_load", e.Message));
            }

            var d = new BundlerConfig();
            d.outputPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "UnityPackageBundler", "MyStarterBundle.unitypackage");
            var downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            d.watchFolder = Directory.Exists(downloads) ? downloads : "";
            return d;
        }

        public static void Save(BundlerConfig c)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
                var tmp = ConfigPath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(c, true), Encoding.UTF8);
                SafeFile.Replace(tmp, ConfigPath, ConfigPath + ".bak");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PackageBundler] " + Txt.F("warn_cfg_save", e.Message));
            }
        }
    }

    internal static class SafeFile
    {
        /// <summary>書き終えた tmp を path に入れ替える。途中で落ちても、前のファイルか新しいファイルのどちらかが残る</summary>
        public static void Replace(string tmp, string path, string backup = null)
        {
            if (!File.Exists(path)) { File.Move(tmp, path); return; }
            try { File.Replace(tmp, path, backup); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is PlatformNotSupportedException)
            {
                // クラウド同期のフォルダやネットワーク上では、入れ替えができないことがある
                Swap(tmp, path, backup);
            }
        }

        /// <summary>前のファイルを別名にしてから置く。置けなければ元に戻す</summary>
        internal static void Swap(string tmp, string path, string backup)
        {
            var old = backup ?? path + ".old";
            if (File.Exists(path))
            {
                if (File.Exists(old)) File.Delete(old);
                File.Move(path, old);
            }
            try { File.Move(tmp, path); }
            catch (Exception)
            {
                if (!File.Exists(path) && File.Exists(old)) File.Move(old, path);
                throw;
            }
            if (backup == null)
                try { File.Delete(old); } catch (Exception) { /* 残っても動作には影響しない */ }
        }
    }

    // ================================================================== 圧縮しない gzip
    /// <summary>
    /// すぐ読み込んで捨てる一時ファイル用。Unity の GZipStream は「圧縮しない」を指定しても圧縮して遅いので、自分で書く。
    /// 形式は普通の gzip（deflate の無圧縮ブロック）。
    /// </summary>
    internal class StoredGzipStream : Stream
    {
        readonly Stream s;
        readonly byte[] buf = new byte[65535];
        int used;
        uint crc = 0xFFFFFFFF, length;
        bool closed;
        static readonly uint[][] table = MakeTable();

        public StoredGzipStream(Stream s)
        {
            this.s = s;
            var name = Encoding.ASCII.GetBytes("archtemp.tar");   // Unity が書き出すものと同じ名前
            s.Write(new byte[] { 0x1f, 0x8b, 8, 8, 0, 0, 0, 0, 0, 0 }, 0, 10);
            s.Write(name, 0, name.Length);
            s.WriteByte(0);
        }

        static uint[][] MakeTable()
        {
            var t = new uint[8][];
            for (int k = 0; k < 8; k++) t[k] = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
                t[0][i] = c;
            }
            for (int k = 1; k < 8; k++)
                for (int i = 0; i < 256; i++) t[k][i] = (t[k - 1][i] >> 8) ^ t[0][t[k - 1][i] & 255];
            return t;
        }

        void AddCrc(byte[] b, int i, int n)
        {
            uint c = crc;
            uint[] t0 = table[0], t1 = table[1], t2 = table[2], t3 = table[3], t4 = table[4], t5 = table[5], t6 = table[6], t7 = table[7];
            for (; n >= 8; n -= 8, i += 8)
            {
                c ^= (uint)(b[i] | b[i + 1] << 8 | b[i + 2] << 16 | b[i + 3] << 24);
                c = t7[c & 255] ^ t6[(c >> 8) & 255] ^ t5[(c >> 16) & 255] ^ t4[c >> 24]
                    ^ t3[b[i + 4]] ^ t2[b[i + 5]] ^ t1[b[i + 6]] ^ t0[b[i + 7]];
            }
            for (; n > 0; n--, i++) c = t0[(c ^ b[i]) & 255] ^ (c >> 8);
            crc = c;
        }

        void Block(bool last)
        {
            s.WriteByte((byte)(last ? 1 : 0));
            s.WriteByte((byte)used); s.WriteByte((byte)(used >> 8));
            s.WriteByte((byte)~used); s.WriteByte((byte)(~used >> 8));
            s.Write(buf, 0, used);
            used = 0;
        }

        public override void Write(byte[] b, int offset, int count)
        {
            AddCrc(b, offset, count);
            length += (uint)count;
            while (count > 0)
            {
                if (used == buf.Length) Block(false);
                int n = Math.Min(count, buf.Length - used);
                Buffer.BlockCopy(b, offset, buf, used, n);
                used += n; offset += n; count -= n;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !closed)
            {
                closed = true;
                Block(true);
                s.Write(BitConverter.GetBytes(~crc), 0, 4);
                s.Write(BitConverter.GetBytes(length), 0, 4);
                s.Dispose();
            }
            base.Dispose(disposing);
        }

        public override bool CanRead { get { return false; } }
        public override bool CanSeek { get { return false; } }
        public override bool CanWrite { get { return true; } }
        public override long Length { get { throw new NotSupportedException(); } }
        public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }
        public override void Flush() { }
        public override int Read(byte[] b, int offset, int count) { throw new NotSupportedException(); }
        public override long Seek(long offset, SeekOrigin origin) { throw new NotSupportedException(); }
        public override void SetLength(long value) { throw new NotSupportedException(); }
    }

    // ================================================================== tar 読み込み
    internal class TarReader
    {
        readonly Stream s;
        readonly byte[] header = new byte[512];
        readonly long expected;   // 展開後の大きさ（gzip の末尾に書いてある下位 32 ビット）。分からないときは -1
        long remaining, padding, total;
        bool any;

        public string Name;
        public long Size;
        public char Type;

        public TarReader(Stream s, long expected = -1) { this.s = s; this.expected = expected; }

        /// <summary>gzip の末尾に書いてある、展開後の大きさ。途中で切れたファイルを見分けるのに使う</summary>
        public static long ExpectedSize(FileStream file)
        {
            long pos = file.Position;
            var b = new byte[4];
            int n = 0;
            if (file.Length >= 18)
            {
                file.Seek(-4, SeekOrigin.End);
                while (n < 4) { int k = file.Read(b, n, 4 - n); if (k <= 0) break; n += k; }
                file.Seek(pos, SeekOrigin.Begin);
            }
            long v = n == 4 ? (uint)(b[0] | b[1] << 8 | b[2] << 16 | b[3] << 24) : 0;
            return v == 0 ? -1 : v;   // 0 は、後ろに空白が付いたファイルかもしれないので確かめない
        }

        public bool Next()
        {
            Skip(remaining + padding);
            remaining = 0; padding = 0;
            string overrideName = null;

            while (true)
            {
                // 途中で切れたもの・壊れたものを「ここで終わり」と間違えると、中身が欠けたまとめパッケージで上書きしてしまう
                int got = ReadUpTo(header, 512);
                if (got == 0 && any && overrideName == null) { CheckTotal(); return false; }   // 終わりの印がない書き出し方のもの
                if (got < 512) throw Broken();
                if (IsZero(header)) { Drain(); CheckTotal(); return false; }   // 最後まで読むと、gzip の検査も働く
                if (!ChecksumOk(header)) throw Broken();
                any = true;

                string name = Str(header, 0, 100);
                // POSIX ustar ("ustar\0") だけが 345 番地に prefix を持つ。GNU 形式 ("ustar  ") では別の用途
                bool posix = Str(header, 257, 6) == "ustar";
                string prefix = posix ? Str(header, 345, 155) : "";
                long size = ParseSize(header, 124);
                char type = header[156] == 0 ? '0' : (char)header[156];

                remaining = size;
                padding = (512 - size % 512) % 512;

                if (type == 'L' || type == 'x' || type == 'g')
                {
                    byte[] data = ReadData();
                    if (type == 'L') overrideName = Encoding.UTF8.GetString(data).TrimEnd('\0');
                    else if (type == 'x')
                    {
                        var p = PaxPath(data);
                        if (p != null) overrideName = p;
                    }
                    continue;
                }

                Name = overrideName ?? (prefix.Length > 0 ? prefix + "/" + name : name);
                Size = size;
                Type = type;
                return true;
            }
        }

        public byte[] ReadData()
        {
            if (remaining > int.MaxValue) throw new IOException(Txt.Tr("err_entry_big"));
            var buf = new byte[remaining];
            if (!ReadFully(buf, buf.Length)) throw new EndOfStreamException(Txt.Tr("err_truncated"));
            remaining = 0;
            Skip(padding);
            padding = 0;
            return buf;
        }

        public void CopyDataTo(Stream dst)
        {
            var buf = new byte[81920];
            while (remaining > 0)
            {
                int n = s.Read(buf, 0, (int)Math.Min(buf.Length, remaining));
                if (n <= 0) throw new EndOfStreamException(Txt.Tr("err_truncated"));
                dst.Write(buf, 0, n);
                remaining -= n;
                total += n;
            }
            Skip(padding);
            padding = 0;
        }

        void Skip(long count)
        {
            if (count <= 0) return;
            var buf = new byte[8192];
            while (count > 0)
            {
                int n = s.Read(buf, 0, (int)Math.Min(buf.Length, count));
                if (n <= 0) throw new EndOfStreamException(Txt.Tr("err_truncated"));
                count -= n;
                total += n;
            }
        }

        bool ReadFully(byte[] buf, int count) { return ReadUpTo(buf, count) == count; }

        int ReadUpTo(byte[] buf, int count)
        {
            int off = 0;
            while (off < count)
            {
                int r = s.Read(buf, off, count - off);
                if (r <= 0) break;
                off += r;
            }
            total += off;
            return off;
        }

        void Drain()
        {
            var buf = new byte[8192];
            int n;
            while ((n = s.Read(buf, 0, buf.Length)) > 0) total += n;
        }

        void CheckTotal() { if (expected >= 0 && (total & 0xFFFFFFFFL) != expected) throw Broken(); }

        static Exception Broken() { return new EndOfStreamException(Txt.Tr("err_truncated")); }

        static bool ChecksumOk(byte[] h)
        {
            int unsigned = 0, signed = 0;   // 符号付きで数える古い書き方もある
            for (int i = 0; i < 512; i++)
            {
                byte b = i >= 148 && i < 156 ? (byte)' ' : h[i];
                unsigned += b; signed += (sbyte)b;
            }
            int v = 0; bool digit = false;
            for (int i = 148; i < 156; i++)
            {
                if (h[i] >= '0' && h[i] <= '7') { v = v * 8 + (h[i] - '0'); digit = true; }
                else if (digit) break;
                else if (h[i] != ' ' && h[i] != 0) return false;
            }
            return digit && (v == unsigned || v == signed);
        }

        static bool IsZero(byte[] b)
        {
            for (int i = 0; i < b.Length; i++) if (b[i] != 0) return false;
            return true;
        }

        static string Str(byte[] h, int off, int len)
        {
            int end = off;
            while (end < off + len && h[end] != 0) end++;
            return Encoding.UTF8.GetString(h, off, end - off);
        }

        static long ParseSize(byte[] h, int off)
        {
            if ((h[off] & 0x80) != 0)
            {
                long v = 0;
                for (int i = off + 1; i < off + 12; i++) v = (v << 8) | h[i];
                return v;
            }
            string str = Encoding.ASCII.GetString(h, off, 12).TrimStart(' ', '\0');
            int z = str.IndexOfAny(new[] { '\0', ' ' });
            if (z >= 0) str = str.Substring(0, z);
            return str.Length == 0 ? 0 : Convert.ToInt64(str, 8);
        }

        static string PaxPath(byte[] data)
        {
            int i = 0;
            while (i < data.Length)
            {
                int sp = Array.IndexOf(data, (byte)' ', i);
                if (sp < 0) break;
                int len;
                if (!int.TryParse(Encoding.ASCII.GetString(data, i, sp - i), out len) || len <= 0) break;
                if (i + len > data.Length || i + len - sp - 2 < 0) break;
                string rec = Encoding.UTF8.GetString(data, sp + 1, i + len - sp - 2);
                if (rec.StartsWith("path=")) return rec.Substring(5);
                i += len;
            }
            return null;
        }
    }

    // ================================================================== tar 書き込み
    internal static class TarWriter
    {
        public static void WriteHeader(Stream o, string name, long size)
        {
            WriteHeader(o, name, size, '0', "0000644");
        }

        /// <summary>フォルダ項目（Unity の書き出しと同じく GUID ごとに入れる）</summary>
        public static void WriteDir(Stream o, string guid)
        {
            WriteHeader(o, guid + "/", 0, '5', "0000777");
        }

        static void WriteHeader(Stream o, string name, long size, char type, string mode)
        {
            var h = new byte[512];
            var nb = Encoding.UTF8.GetBytes(name);
            if (nb.Length > 100) throw new IOException(Txt.F("err_name_long", name));
            if (size > 077777777777L) throw new IOException(Txt.F("err_file_big", name));

            Array.Copy(nb, h, nb.Length);
            Put(h, 100, mode);
            Put(h, 108, "0000000");
            Put(h, 116, "0000000");
            Put(h, 124, Convert.ToString(size, 8).PadLeft(11, '0'));
            Put(h, 136, Convert.ToString(DateTimeOffset.UtcNow.ToUnixTimeSeconds(), 8).PadLeft(11, '0'));
            for (int i = 148; i < 156; i++) h[i] = (byte)' ';
            h[156] = (byte)type;
            Put(h, 257, "ustar  "); // GNU 形式（Unity の書き出しと同じ）。264 は 0 のまま

            int sum = 0;
            for (int i = 0; i < 512; i++) sum += h[i];
            Put(h, 148, Convert.ToString(sum, 8).PadLeft(6, '0'));
            h[154] = 0;
            h[155] = (byte)' ';

            o.Write(h, 0, 512);
        }

        public static void WriteBytes(Stream o, string name, byte[] data)
        {
            WriteHeader(o, name, data.Length);
            o.Write(data, 0, data.Length);
            Pad(o, data.Length);
        }

        public static void Pad(Stream o, long size)
        {
            long p = (512 - size % 512) % 512;
            if (p > 0) o.Write(new byte[p], 0, (int)p);
        }

        public static void Finish(Stream o)
        {
            o.Write(new byte[1024], 0, 1024);
        }

        static void Put(byte[] h, int off, string s)
        {
            var b = Encoding.ASCII.GetBytes(s);
            Array.Copy(b, 0, h, off, b.Length);
        }
    }

    // ================================================================== 合成処理
    public static class Bundler
    {
        public class ExtraAsset
        {
            public string guid;
            public string pathname;
            public byte[] asset; // フォルダなら null
            public byte[] meta;
        }

        static readonly Regex GuidRe = new Regex("^[0-9a-fA-F]{32}$");

        internal static bool IsFile(char t) { return t == '0' || t == '7'; }

        internal static bool SplitEntry(string name, out string guid, out string file)
        {
            guid = null; file = null;
            while (name.StartsWith("./")) name = name.Substring(2);
            int slash = name.IndexOf('/');
            if (slash < 0) return false;
            guid = name.Substring(0, slash);
            file = name.Substring(slash + 1);
            if (!GuidRe.IsMatch(guid) || file.Length == 0 || file.Contains("/")) return false;
            guid = guid.ToLowerInvariant();
            return true;
        }

        internal static Stream OpenPackage(string path) { return OpenPackage(File.OpenRead(path)); }

        internal static Stream OpenPackage(FileStream file)
        {
            return new GZipStream(new BufferedStream(file, 1 << 16), CompressionMode.Decompress);
        }

        static string FirstLine(string s)
        {
            int nl = s.IndexOf('\n');
            return (nl >= 0 ? s.Substring(0, nl) : s).Trim();
        }

        /// <summary>gzip の中の名前が Unity の書き出すものと違うと、インポートしても無反応になる（名前なしは読める）</summary>
        public static bool UnityCanRead(string path)
        {
            using (var f = File.OpenRead(path))
            {
                var h = new byte[23];
                int n = f.Read(h, 0, h.Length);
                if (n < h.Length || h[0] != 0x1f || h[1] != 0x8b || (h[3] & 8) == 0 || (h[3] & 4) != 0) return true;
                return Encoding.ASCII.GetString(h, 10, 13) == "archtemp.tar\0";
            }
        }

        /// <summary>sources を順に合成して outputPath に書き出す。後ろのものほど優先。結果ログを返す。</summary>
        /// <param name="only">指定すると、この番号の sources に入っているものだけを書き出す</param>
        /// <param name="skip">書き出さないもの</param>
        /// <param name="temporary">すぐ読み込んで捨てる一時ファイル。圧縮しないで速く書く</param>
        public static string Build(IList<string> sources, string outputPath, IList<ExtraAsset> extras, Action<string, float> progress,
            HashSet<int> only = null, HashSet<string> skip = null, bool temporary = false)
        {
            int n = sources.Count;
            var winner = new Dictionary<string, int>();
            var pathOf = new Dictionary<string, string>();
            var hasAsset = new HashSet<string>();
            var overrides = new Dictionary<(int, int), int>();
            var wanted = new HashSet<string>();

            // 進み具合は、読んだ量で出す（大きいパッケージの途中でも進むように）
            var sizes = sources.Select(x => new FileInfo(x).Length).ToList();
            float reported = -1;
            Action<string, float, float, int, List<int>, FileStream> report = (key, from, to, i, targets, file) =>
            {
                if (progress == null) return;
                double all = 0, done = 0;
                foreach (var t in targets) { all += sizes[t]; if (t < i) done += sizes[t]; }
                if (file != null) done += file.Position;
                float p = from + (to - from) * (float)(done / Math.Max(1, all));
                if (p < reported + 0.005f) return;
                reported = p;
                progress(Txt.F(key, Path.GetFileName(sources[i])), p);
            };
            var every = Enumerable.Range(0, n).ToList();

            // 1 周目: どのパッケージのどのアセットを採用するか決める
            for (int i = 0; i < n; i++)
            {
                var seen = new HashSet<string>();
                try
                {
                    using (var input = File.OpenRead(sources[i]))
                    using (var st = OpenPackage(input))
                    {
                        var tr = new TarReader(st, TarReader.ExpectedSize(input));
                        while (tr.Next())
                        {
                            report("prog_scan", 0f, 0.25f, i, every, input);
                            string guid, file;
                            if (!IsFile(tr.Type) || !SplitEntry(tr.Name, out guid, out file)) continue;
                            if (seen.Add(guid))
                            {
                                if (only != null && only.Contains(i)) wanted.Add(guid);
                                int prev;
                                if (winner.TryGetValue(guid, out prev) && prev != i)
                                {
                                    int c;
                                    overrides.TryGetValue((prev, i), out c);
                                    overrides[(prev, i)] = c + 1;
                                }
                                winner[guid] = i;
                                hasAsset.Remove(guid);
                            }
                            if (file == "asset") hasAsset.Add(guid);
                            else if (file == "pathname") pathOf[guid] = FirstLine(Encoding.UTF8.GetString(tr.ReadData()));
                        }
                    }
                }
                catch (Exception e) when (!(e is OperationCanceledException))
                {
                    // どのパッケージが原因か分かるように、名前を付けて知らせる
                    throw new IOException(Path.GetFileName(sources[i]) + "\n" + e.Message, e);
                }
            }

            if (only != null)
            {
                foreach (var g in winner.Keys.ToList())
                    if (!wanted.Contains(g) || (skip != null && skip.Contains(g))) winner.Remove(g);
                foreach (var k in overrides.Keys.Where(k => !only.Contains(k.Item1) || !only.Contains(k.Item2)).ToList()) overrides.Remove(k);
            }

            if (extras != null)
            {
                foreach (var x in extras)
                {
                    var g = x.guid.ToLowerInvariant();
                    winner[g] = -1;
                    pathOf[g] = x.pathname;
                    if (x.asset != null) hasAsset.Add(g); else hasAsset.Remove(g);
                }
            }

            var conflicts = winner.Keys
                .Where(g => hasAsset.Contains(g) && pathOf.ContainsKey(g))
                .GroupBy(g => pathOf[g], StringComparer.OrdinalIgnoreCase)
                .Where(gr => gr.Count() > 1)
                .Select(gr => gr.Key)
                .OrderBy(p => p)
                .ToList();

            // 2 周目: 採用したエントリだけを新しいパッケージへコピー
            string tmp = outputPath + ".tmp";
            try
            {
                using (var fs = File.Create(tmp))
                using (var gz = temporary ? (Stream)new StoredGzipStream(fs) : new GZipStream(fs, System.IO.Compression.CompressionLevel.Optimal))
                {
                    var written = new HashSet<string>();
                    var used = new HashSet<int>(winner.Values);
                    var targets = every.Where(used.Contains).ToList();
                    for (int i = 0; i < n; i++)
                    {
                        if (!used.Contains(i)) continue;
                        using (var input = File.OpenRead(sources[i]))
                        using (var st = OpenPackage(input))
                        {
                            var tr = new TarReader(st, TarReader.ExpectedSize(input));
                            while (tr.Next())
                            {
                                report("prog_write", 0.25f, 1f, i, targets, input);
                                string guid, file;
                                if (!IsFile(tr.Type) || !SplitEntry(tr.Name, out guid, out file)) continue;
                                int w;
                                if (!winner.TryGetValue(guid, out w) || w != i) continue;
                                string entry = guid + "/" + file;
                                if (!written.Add(entry)) continue;
                                if (written.Add(guid + "/")) TarWriter.WriteDir(gz, guid);
                                TarWriter.WriteHeader(gz, entry, tr.Size);
                                tr.CopyDataTo(gz);
                                TarWriter.Pad(gz, tr.Size);
                            }
                        }
                    }

                    if (extras != null)
                    {
                        foreach (var x in extras)
                        {
                            var g = x.guid.ToLowerInvariant();
                            TarWriter.WriteDir(gz, g);
                            if (x.asset != null) TarWriter.WriteBytes(gz, g + "/asset", x.asset);
                            TarWriter.WriteBytes(gz, g + "/asset.meta", x.meta);
                            TarWriter.WriteBytes(gz, g + "/pathname", Encoding.UTF8.GetBytes(x.pathname));
                        }
                    }

                    TarWriter.Finish(gz);
                }

                SafeFile.Replace(tmp, outputPath);
            }
            finally
            {
                if (File.Exists(tmp)) File.Delete(tmp);
            }

            // ログ
            var sb = new StringBuilder();
            long size = new FileInfo(outputPath).Length;
            sb.AppendLine(Txt.F("log_done", DateTime.Now.ToString("yyyy/MM/dd HH:mm"), only != null ? only.Count : n, winner.Count, size / 1048576f));
            foreach (var kv in overrides.OrderBy(k => k.Key.Item2).ThenBy(k => k.Key.Item1))
            {
                sb.AppendLine(Txt.F("log_override",
                    Path.GetFileName(sources[kv.Key.Item1]), kv.Value, Path.GetFileName(sources[kv.Key.Item2])));
            }
            if (conflicts.Count > 0)
            {
                sb.AppendLine(Txt.F("log_conflict", conflicts.Count));
                foreach (var c in conflicts.Take(20)) sb.AppendLine("    " + c);
                if (conflicts.Count > 20) sb.AppendLine(Txt.F("log_more", conflicts.Count - 20));
            }
            if (extras != null && extras.Count > 0) sb.AppendLine(Txt.Tr("log_self"));
            return sb.ToString().TrimEnd();
        }
    }

    // ================================================================== バージョン判定
    // ================================================================== zip の中の .unitypackage
    /// <summary>
    /// BOOTH の zip を解凍せずに扱う。zip 内のファイルは「zipのパス::中のパス」という文字列で表す。
    /// 取り出したものは %LOCALAPPDATA%\UnityPackageBundler\FromZip に置き、使われなくなったら消す。
    /// </summary>
    internal static class ZipUtil
    {
        public const string Sep = "::";

        public static bool IsZip(string p) { return p != null && p.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && !p.Contains(Sep); }
        public static bool IsRef(string p) { return p != null && p.Contains(Sep); }
        public static string ZipOf(string r) { return r.Substring(0, r.IndexOf(Sep, StringComparison.Ordinal)); }
        public static string EntryOf(string r) { return r.Substring(r.IndexOf(Sep, StringComparison.Ordinal) + Sep.Length); }

        public static string ExtractRoot
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "UnityPackageBundler", "FromZip");
            }
        }

        // BOOTH の zip は日本語名が Shift_JIS のことがある（UTF-8 の印があるものは自動で UTF-8 になる）
        static Encoding NameEncoding()
        {
            try { return Encoding.GetEncoding(932); } catch (Exception) { return null; }
        }

        internal static ZipArchive Open(Stream fs)
        {
            var enc = NameEncoding();
            return enc != null ? new ZipArchive(fs, ZipArchiveMode.Read, false, enc) : new ZipArchive(fs, ZipArchiveMode.Read);
        }

        // 中身の一覧はファイルの更新日時ごとに覚えておく（ウィンドウを選ぶたびに読み直さない）
        static readonly Dictionary<string, KeyValuePair<DateTime, List<string>>> cache =
            new Dictionary<string, KeyValuePair<DateTime, List<string>>>(StringComparer.OrdinalIgnoreCase);

        /// <summary>zip 内の .unitypackage を「zip::中のパス」の形で返す。開けなければ例外。</summary>
        static readonly Dictionary<string, long> entrySizes = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

        /// <summary>実際に読む量。zip の中なら .unitypackage の部分だけ（zip 全体ではない）</summary>
        public static long ReadSize(string p)
        {
            if (!IsRef(p)) return new FileInfo(p).Length;
            long n;
            lock (entrySizes) if (entrySizes.TryGetValue(p, out n)) return n;
            return new FileInfo(ZipOf(p)).Length;
        }

        public static List<string> ListPackages(string zip)
        {
            var t = File.GetLastWriteTimeUtc(zip);
            KeyValuePair<DateTime, List<string>> hit;
            lock (cache) { if (cache.TryGetValue(zip, out hit) && hit.Key == t) return hit.Value; }

            var list = new List<string>();
            using (var fs = File.OpenRead(zip))
            using (var za = Open(fs))
            {
                foreach (var e in za.Entries)
                {
                    if (e.FullName.EndsWith("/")) continue;
                    if (e.FullName.StartsWith("__MACOSX/", StringComparison.OrdinalIgnoreCase)) continue;
                    if (e.Name.StartsWith("._")) continue;
                    if (e.FullName.EndsWith(".unitypackage", StringComparison.OrdinalIgnoreCase))
                    {
                        list.Add(zip + Sep + e.FullName);
                        lock (entrySizes) entrySizes[zip + Sep + e.FullName] = e.CompressedLength;
                    }
                }
            }
            lock (cache) { cache[zip] = new KeyValuePair<DateTime, List<string>>(t, list); }
            return list;
        }

        /// <summary>zip 内の 1 つを取り出して、そのファイルのパスを返す。</summary>
        public static string Extract(string zipRef)
        {
            string zip = ZipOf(zipRef), entryName = EntryOf(zipRef);
            var dir = Path.Combine(ExtractRoot, Safe(Path.GetFileNameWithoutExtension(zip)));
            string name = Path.GetFileName(entryName.Replace('\\', '/')), dst;
            using (var fs = File.OpenRead(zip))
            using (var za = Open(fs))
            {
                var e = za.Entries.FirstOrDefault(x => x.FullName == entryName);
                if (e == null) throw new FileNotFoundException(entryName);
                // 同じ zip に同じ名前のものがほかにもあれば、zip の中のフォルダ名で分ける
                var label = InnerLabel(entryName, za.Entries.Select(x => x.FullName).Where(x => !x.StartsWith("__MACOSX/", StringComparison.OrdinalIgnoreCase)));
                if (label != null) dir = Path.Combine(dir, SubDir(entryName, label));
                // 同じ名前の別の zip から取り出したものが残っていれば、上書きしないで別の場所に置く
                var time = File.GetLastWriteTimeUtc(zip);
                var baseDir = dir;
                for (int i = 2; ; i++)
                {
                    dst = Path.Combine(dir, Safe(name));
                    var old = new FileInfo(dst);
                    if (!old.Exists || (old.Length == e.Length && Math.Abs((old.LastWriteTimeUtc - time).TotalSeconds) < 3)) break;
                    dir = baseDir + " (" + i + ")";
                }
                // もう取り出してある同じものは、書き直さない（保存中で読んでいる最中のこともある）
                if (File.Exists(dst))
                {
                    try { File.SetCreationTimeUtc(dst, DateTime.UtcNow); } catch (Exception) { /* 片付けの目安に使うだけ */ }
                    return dst;
                }
                Directory.CreateDirectory(dir);
                using (var src = e.Open())
                using (var outFs = File.Create(dst))
                    src.CopyTo(outFs);
            }
            File.SetLastWriteTimeUtc(dst, File.GetLastWriteTimeUtc(zip));
            return dst;
        }

        static string FolderOf(string entryName)
        {
            var e = entryName.Replace('\\', '/');
            return e.Substring(0, Math.Max(0, e.LastIndexOf('/')));
        }

        /// <summary>
        /// 同じ zip に同じ名前のパッケージが 2 つ以上あるときに、区別するための短い名前（zip の中のフォルダ）。1 つだけなら null。
        /// 長いフォルダ名は途中を省く（長いと Windows で開けない）。省いて同じになったら番号を付ける
        /// </summary>
        static string InnerLabel(string entryName, IEnumerable<string> entries)
        {
            Func<string, string> nameOf = x => { x = x.Replace('\\', '/'); return x.Substring(x.LastIndexOf('/') + 1); };
            var name = nameOf(entryName);
            var same = entries.Where(x => string.Equals(nameOf(x), name, StringComparison.OrdinalIgnoreCase)).ToList();
            if (same.Count < 2) return null;
            Func<string, string> shorten = x =>
            {
                var f = FolderOf(x).Replace('/', '_').Trim();
                return f.Length <= 40 ? f : f.Substring(0, 19) + "…" + f.Substring(f.Length - 20);
            };
            var label = shorten(entryName);
            var alike = same.Where(x => string.Equals(shorten(x), label, StringComparison.OrdinalIgnoreCase)).OrderBy(x => x, StringComparer.Ordinal).ToList();
            return alike.Count < 2 ? label : label + " #" + (alike.IndexOf(entryName) + 1);
        }

        /// <summary>取り出し先のフォルダ名。zip の中のどのフォルダのものか、番号で必ず区別する</summary>
        static string SubDir(string entryName, string label)
        {
            uint h = 2166136261;
            foreach (var c in FolderOf(entryName)) h = unchecked((h ^ c) * 16777619);
            return (Safe(label).Trim() + "_" + h.ToString("x8")).TrimStart('_');
        }

        public static string Safe(string name)
        {
            foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return name;
        }

        /// <summary>「このプロジェクトから追加」で書き出したものか</summary>
        public static bool IsProjectExport(string path)
        {
            try { return !IsRef(path) && Path.GetFullPath(path).StartsWith(Path.GetFullPath(Path.Combine(ExtractRoot, "_Project")) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase); }
            catch (Exception) { return false; }
        }

        /// <summary>取り出したファイルの、ExtractRoot から下のフォルダ（zip の名前、同名があるときは zip の中のフォルダ）</summary>
        static string[] ExtractDirs(string path)
        {
            var rest = Path.GetDirectoryName(Path.GetFullPath(path)).Substring(Path.GetFullPath(ExtractRoot).Length);
            return rest.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries);
        }

        /// <summary>取り出したファイルの、元の zip の名前</summary>
        public static string ExtractedZipName(string path)
        {
            try { return ExtractDirs(path).FirstOrDefault(); }
            catch (Exception) { return null; }
        }

        /// <summary>同じ zip に同じ名前のパッケージが 2 つ以上あるときに、区別するための zip の中のフォルダ名。なければ空</summary>
        public static string InnerFolder(string path)
        {
            try
            {
                if (IsRef(path))
                {
                    return InnerLabel(EntryOf(path), ListPackages(ZipOf(path)).Select(EntryOf)) ?? "";
                }
                if (!IsExtracted(path) || IsProjectExport(path)) return "";
                var dirs = ExtractDirs(path);
                return dirs.Length < 2 ? "" : Regex.Replace(dirs[1], @"_?[0-9a-f]{8}( \(\d+\))?$", "");
            }
            catch (Exception) { return ""; }
        }

        /// <summary>同じ zip に入っている、同じ名前の別のパッケージ（アバター別など）と分かるか</summary>
        public static bool IsSibling(string a, string b)
        {
            Func<string, string> key = x => Regex.Replace(InnerFolder(x).ToLowerInvariant(), @"[^\p{L}]+", "");
            string x1 = key(a), x2 = key(b);
            return x1.Length > 0 && x2.Length > 0 && x1 != x2;
        }

        public static bool IsExtracted(string path)
        {
            try { return Path.GetFullPath(path).StartsWith(Path.GetFullPath(ExtractRoot), StringComparison.OrdinalIgnoreCase); }
            catch (Exception) { return false; }
        }

        /// <summary>取り出したファイルのうち、もう一覧にないものを消す。</summary>
        public static void Cleanup(IEnumerable<string> inUse)
        {
            if (BundleJob.Running) return;   // 裏で読んでいるファイルを消さない（終わったあとに片付ける）
            try
            {
                if (!Directory.Exists(ExtractRoot)) return;
                var keep = new HashSet<string>(inUse.Where(p => !string.IsNullOrEmpty(p)).Select(p =>
                {
                    try { return Path.GetFullPath(p); } catch (Exception) { return p; }
                }), StringComparer.OrdinalIgnoreCase);
                // 別の Unity で追加したばかりのもの（保存済みの一覧にあるもの・取り出してすぐのもの）は消さない
                foreach (var s in BundlerConfigStore.Load().sources)
                    if (!string.IsNullOrEmpty(s.path)) try { keep.Add(Path.GetFullPath(s.path)); } catch (Exception) { }
                foreach (var f in Directory.GetFiles(ExtractRoot, "*.unitypackage", SearchOption.AllDirectories))
                    if (!keep.Contains(Path.GetFullPath(f)) && (DateTime.UtcNow - File.GetCreationTimeUtc(f)).TotalHours > 1) File.Delete(f);
                foreach (var d in Directory.GetDirectories(ExtractRoot, "*", SearchOption.AllDirectories).OrderByDescending(x => x.Length))
                    if (!Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d);
            }
            catch (Exception) { /* 消せなくても動作には影響しない */ }
        }

        public static DateTime TimeOf(string p)
        {
            var real = IsRef(p) ? ZipOf(p) : p;
            return File.Exists(real) ? File.GetLastWriteTimeUtc(real) : DateTime.MinValue;
        }
    }

    // ================================================================== 裏での書き出し
    /// <summary>
    /// パッケージの書き出しを裏で行う（同時に 1 つだけ）。その間も Unity は使える。
    /// スクリプトの再コンパイルが入ると裏の処理が消えるので、終わるまで待ってもらう。
    /// </summary>
    [InitializeOnLoad]
    internal static class BundleJob
    {
        public static bool Running { get; private set; }
        public static string Key { get; private set; }   // 何をしているか（どのボタンの場所にバーを出すか）
        static volatile float value;
        static volatile bool cancel;

        static BundleJob()
        {
            // 再生ボタンなどで、待たずに読み込み直されるとき。書きかけは捨てる（元のファイルはそのまま残る）
            AssemblyReloadEvents.beforeAssemblyReload += () =>
            {
                if (!Running) return;
                cancel = true;
                EditorApplication.UnlockReloadAssemblies();
            };
        }

        public static float Value { get { return value; } }

        public static void Report(string msg, float p)
        {
            if (cancel) throw new OperationCanceledException();
            value = p;
        }

        /// <summary>メインのスレッドで呼ぶ。work は裏で動くので、Unity の機能は使えない</summary>
        public static async System.Threading.Tasks.Task<string> Run(string key, Func<string> work)
        {
            Running = true; Key = key; value = 0; cancel = false;
            int id = Progress.Start("Package Bundler");
            EditorApplication.CallbackFunction tick = () => Progress.Report(id, value);
            EditorApplication.update += tick;
            EditorApplication.LockReloadAssemblies();
            try { return await System.Threading.Tasks.Task.Run(work); }
            finally
            {
                EditorApplication.UnlockReloadAssemblies();
                EditorApplication.update -= tick;
                Progress.Remove(id);
                Running = false;
            }
        }
    }

    // ================================================================== zip に複数入っていたときの選択画面
    internal class ZipPickWindow : EditorWindow
    {
        List<string> items, labels;
        bool[] on;
        bool single;
        int chosen;
        string message;
        Action<List<string>> done;
        Vector2 scroll;

        public static void Show(string zip, List<string> refs, bool single, Action<List<string>> done)
        {
            var w = CreateInstance<ZipPickWindow>();
            w.titleContent = new GUIContent(Txt.Tr("zip_pick_title"));
            w.items = refs;
            // 同じ名前のものは、zip の中のフォルダ名で見分ける
            w.labels = refs.Select(x =>
            {
                var inner = ZipUtil.InnerFolder(x);
                return Path.GetFileName(ZipUtil.EntryOf(x).Replace('\\', '/')) + (inner.Length > 0 ? "  (" + inner + ")" : "");
            }).ToList();
            w.on = new bool[refs.Count];
            w.single = single;
            w.message = Txt.F(single ? "zip_pick_one" : "zip_pick_msg", Path.GetFileName(zip));
            w.done = done;
            w.minSize = new Vector2(420, 160 + 22 * Math.Min(refs.Count, 10));
            w.maxSize = new Vector2(900, 900);
            w.ShowUtility();
        }

        void OnGUI()
        {
            if (items == null || labels == null || done == null) { Close(); return; }
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField(message, EditorStyles.wordWrappedLabel);
            EditorGUILayout.Space(4);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            for (int i = 0; i < items.Count; i++)
            {
                var label = labels[i];
                if (single)
                {
                    if (EditorGUILayout.ToggleLeft(label, chosen == i)) chosen = i;
                }
                else on[i] = EditorGUILayout.ToggleLeft(label, on[i]);
            }
            EditorGUILayout.EndScrollView();
            GUILayout.FlexibleSpace();
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(Txt.Tr("dlg_cancel"), GUILayout.Width(110))) { done = null; Close(); }
                GUI.enabled = single || on.Any(x => x);
                if (GUILayout.Button(Txt.Tr("btn_add"), GUILayout.Width(110)))
                {
                    var picked = single ? new List<string> { items[chosen] }
                                        : items.Where((x, i) => on[i]).ToList();
                    var cb = done; done = null;
                    Close();
                    if (cb != null) cb(picked);
                }
                GUI.enabled = true;
            }
            EditorGUILayout.Space(6);
        }
    }

    // ================================================================== 元のファイル探し
    /// <summary>
    /// 「更新版を探す場所」にある .unitypackage／zip の中身（GUID と中身のハッシュ）の一覧。
    /// プロジェクトのフォルダから書き出すときに、元のファイル名を見つけるのに使う。
    /// 一度読んだファイルは %LOCALAPPDATA%\UnityPackageBundler\content_index.bin に覚えておき、
    /// 次回は増えた・変わったファイルだけ読む。重いので別スレッドで動かす。
    /// </summary>
    internal static class OriginIndex
    {
        public class Cand
        {
            public string path;
            public long size, ticks;
            public Guid[] guids;
            public ulong[] hashes;
        }

        public static volatile bool Running, Done;
        public static volatile int Total, Finished, NewlyRead;
        public static long BytesRead, TotalBytes;
        public static double ReadStart;                // 読み始めた時刻（EditorApplication とは別の時計）
        static readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        public static double Now { get { return clock.Elapsed.TotalSeconds; } }

        /// <summary>残りの見込み秒数。まだ見積もれないときは -1</summary>
        public static double Remaining()
        {
            long done = System.Threading.Interlocked.Read(ref BytesRead);
            double t = Now - ReadStart;
            if (TotalBytes <= 0) return Total > 0 ? 0 : -1;   // 全部前回の結果で済むなら、すぐ終わる
            if (done <= 0 || t < 5) return -1;
            return Math.Max(0, t * (TotalBytes - done) / done);
        }
        public static double Seconds;
        public static string Watch;
        public static List<Cand> Cands = new List<Cand>();
        public static Dictionary<Guid, List<KeyValuePair<int, ulong>>> Inv = new Dictionary<Guid, List<KeyValuePair<int, ulong>>>();
        static DateTime finishedAt;

        static string CachePath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "UnityPackageBundler", "content_index.bin");
            }
        }

        static string extrasKey;

        /// <param name="watch">更新版を探す場所（4 階層下まで）</param>
        /// <param name="extras">一覧に登録済みのパッケージ。元のファイルそのものなので候補に入れる</param>
        public static void Start(string watch, List<string> extras)
        {
            if (Running) return;
            var key = string.Join("|", extras.OrderBy(x => x, StringComparer.OrdinalIgnoreCase));
            if (Done && Watch == watch && extrasKey == key && (DateTime.Now - finishedAt).TotalMinutes < 3) return;
            Running = true; Done = false;
            Watch = watch; extrasKey = key; Total = 0; Finished = 0; NewlyRead = 0; BytesRead = 0; TotalBytes = 0;
            System.Threading.Tasks.Task.Run(() => Run(watch, extras));
        }

        static void Run(string watch, List<string> extras)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var cands = new List<Cand>();
            try
            {
                var paths = new List<string>();
                if (!string.IsNullOrEmpty(watch) && Directory.Exists(watch))
                    UnityPackageBundler.ListPackages(watch, 4, paths);
                var seenPaths = new HashSet<string>(paths, StringComparer.OrdinalIgnoreCase);
                foreach (var e in extras)
                    if (File.Exists(e) && seenPaths.Add(e)) paths.Add(e);
                Dictionary<string, Cand> old;
                lock (fileLock) old = new Dictionary<string, Cand>(Known(), StringComparer.OrdinalIgnoreCase);
                // 読む必要があるファイルの合計サイズ（残り時間の見積もりに使う）
                long need = 0;
                foreach (var p in paths)
                {
                    try
                    {
                        var real = ZipUtil.IsRef(p) ? ZipUtil.ZipOf(p) : p;
                        var fi = new FileInfo(real);
                        Cand oc;
                        bool cached = old.TryGetValue(p, out oc) && oc.size == fi.Length && oc.ticks == fi.LastWriteTimeUtc.Ticks;
                        if (!cached) need += ZipUtil.ReadSize(p);
                    }
                    catch (Exception) { }
                }
                TotalBytes = need;
                ReadStart = Now;
                Total = paths.Count;
                var countedZips = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var p in paths)
                {
                    try
                    {
                        var real = ZipUtil.IsRef(p) ? ZipUtil.ZipOf(p) : p;
                        var fi = new FileInfo(real);
                        Cand c;
                        if (old.TryGetValue(p, out c) && c.size == fi.Length && c.ticks == fi.LastWriteTimeUtc.Ticks)
                        {
                            cands.Add(c);
                        }
                        else
                        {
                            c = Read(p);
                            c.size = fi.Length; c.ticks = fi.LastWriteTimeUtc.Ticks;
                            cands.Add(c);
                            lock (fileLock) Known()[p] = c;
                            NewlyRead++;
                            if (NewlyRead % 30 == 0) SaveKnown();
                            System.Threading.Interlocked.Add(ref BytesRead, ZipUtil.ReadSize(p));
                        }
                    }
                    catch (Exception) { }
                    Finished++;
                }
                // 消えたファイルの分は忘れる
                lock (fileLock)
                {
                    foreach (var k in Known().Keys.ToList())
                    {
                        var real = ZipUtil.IsRef(k) ? ZipUtil.ZipOf(k) : k;
                        if (!File.Exists(real)) Known().Remove(k);
                    }
                }
                SaveKnown();
            }
            catch (Exception) { }

            var inv = new Dictionary<Guid, List<KeyValuePair<int, ulong>>>();
            for (int i = 0; i < cands.Count; i++)
            {
                var c = cands[i];
                for (int k = 0; k < c.guids.Length; k++)
                {
                    List<KeyValuePair<int, ulong>> l;
                    if (!inv.TryGetValue(c.guids[k], out l)) inv[c.guids[k]] = l = new List<KeyValuePair<int, ulong>>(1);
                    l.Add(new KeyValuePair<int, ulong>(i, c.hashes[k]));
                }
            }
            Cands = cands; Inv = inv;
            Seconds = sw.Elapsed.TotalSeconds;
            finishedAt = DateTime.Now;
            Done = true; Running = false;
        }

        static Cand Read(string p)
        {
            var guids = new List<Guid>();
            var hashes = new List<ulong>();
            if (ZipUtil.IsRef(p))
            {
                var entryName = ZipUtil.EntryOf(p);
                using (var fs = File.OpenRead(ZipUtil.ZipOf(p)))
                using (var za = ZipUtil.Open(fs))
                {
                    var e = za.Entries.FirstOrDefault(x => x.FullName == entryName);
                    if (e == null) throw new FileNotFoundException(entryName);
                    using (var es = e.Open())
                    using (var gz = new GZipStream(new BufferedStream(es, 1 << 16), CompressionMode.Decompress))
                        ReadTar(gz, guids, hashes);
                }
            }
            else
            {
                using (var fs = File.OpenRead(p))
                {
                    long size = TarReader.ExpectedSize(fs);
                    using (var gz = Bundler.OpenPackage(fs)) ReadTar(gz, guids, hashes, size);
                }
            }
            return new Cand { path = p, guids = guids.ToArray(), hashes = hashes.ToArray() };
        }

        static void ReadTar(Stream st, List<Guid> guids, List<ulong> hashes, long size = -1)
        {
            var tr = new TarReader(st, size);
            while (tr.Next())
            {
                string guid, file;
                if (!Bundler.IsFile(tr.Type) || !Bundler.SplitEntry(tr.Name, out guid, out file)) continue;
                if (file != "asset") continue;
                Guid g;
                if (!Guid.TryParseExact(guid, "N", out g)) continue;
                using (var md5 = System.Security.Cryptography.MD5.Create())
                using (var sink = new System.Security.Cryptography.CryptoStream(Stream.Null, md5, System.Security.Cryptography.CryptoStreamMode.Write))
                {
                    tr.CopyDataTo(sink);
                    sink.FlushFinalBlock();
                    guids.Add(g);
                    hashes.Add(BitConverter.ToUInt64(md5.Hash, 0));
                }
            }
        }

        public static ulong HashFile(string path)
        {
            using (var md5 = System.Security.Cryptography.MD5.Create())
            using (var fs = File.OpenRead(path))
                return BitConverter.ToUInt64(md5.ComputeHash(fs), 0);
        }

        public static string DisplayName(Cand c)
        {
            var p = ZipUtil.IsRef(c.path) ? ZipUtil.EntryOf(c.path).Replace('\\', '/') : c.path;
            return Path.GetFileNameWithoutExtension(p);
        }

        static Dictionary<string, Cand> Load()
        {
            var d = new Dictionary<string, Cand>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(CachePath)) return d;
                using (var br = new BinaryReader(File.OpenRead(CachePath), Encoding.UTF8))
                {
                    if (br.ReadInt32() != 1) return d;
                    int n = br.ReadInt32();
                    for (int i = 0; i < n; i++)
                    {
                        var c = new Cand { path = br.ReadString(), size = br.ReadInt64(), ticks = br.ReadInt64() };
                        int m = br.ReadInt32();
                        c.guids = new Guid[m]; c.hashes = new ulong[m];
                        for (int k = 0; k < m; k++) { c.guids[k] = new Guid(br.ReadBytes(16)); c.hashes[k] = br.ReadUInt64(); }
                        d[c.path] = c;
                    }
                }
            }
            catch (Exception) { d.Clear(); }
            return d;
        }

        // 一度読んだパッケージの中身。元のファイル探しと「同じ中身なら追加しない」の判定で共有して、PC に保存しておく
        static readonly object fileLock = new object();
        static Dictionary<string, Cand> known;

        static Dictionary<string, Cand> Known()
        {
            if (known == null) known = Load();
            return known;
        }

        /// <summary>パッケージの中身。前に読んでいて、ファイルが変わっていなければ読み直さない。</summary>
        public static Cand Get(string path)
        {
            var real = ZipUtil.IsRef(path) ? ZipUtil.ZipOf(path) : path;
            var fi = new FileInfo(real);
            Cand c;
            lock (fileLock)
            {
                if (Known().TryGetValue(path, out c) && c.size == fi.Length && c.ticks == fi.LastWriteTimeUtc.Ticks) return c;
            }
            c = Read(path);
            c.size = fi.Length; c.ticks = fi.LastWriteTimeUtc.Ticks;
            lock (fileLock) Known()[path] = c;
            SaveKnown();
            return c;
        }

        /// <summary>保存しないで読む（書き出したばかりの一時ファイル用）</summary>
        public static Cand ReadOnce(string path) { return Read(path); }

        /// <summary>
        /// 同じ商品の別の版と言えるか。名前が似ているだけの別の商品（Hair01 と Hair02 など）を、更新版と間違えないために使う。
        /// </summary>
        /// <param name="shared">ほかの商品にも入っているファイル（同梱のシェーダーなど）。数えない</param>
        public static bool SameProduct(Dictionary<Guid, ulong> a, Dictionary<Guid, ulong> b, HashSet<Guid> shared)
        {
            var x = a.Keys.Where(g => !shared.Contains(g)).ToList();
            var y = b.Keys.Where(g => !shared.Contains(g)).ToList();
            if (x.Count == 0) x = a.Keys.ToList();
            if (y.Count == 0) y = b.Keys.ToList();
            if (x.Count == 0 || y.Count == 0) return false;
            int kept = x.Count(b.ContainsKey);
            if (kept < 0.5f * Math.Min(x.Count, y.Count)) return false;
            // 一部が別のファイルに入れ替わったのに、残りが 1 つも変わっていないなら、同じものを同梱しただけの別の商品
            // （同じ商品の更新なら、入れ替わったファイルを使っている側も変わる）
            bool replaced = kept < x.Count && y.Any(g => !a.ContainsKey(g));
            return !replaced || a.Any(kv => { ulong h; return b.TryGetValue(kv.Key, out h) && h != kv.Value; });
        }

        /// <summary>一覧のうち、名前の違う商品に入っているファイル</summary>
        static HashSet<Guid> SharedWith(string path, IEnumerable<string> all)
        {
            var stem = VersionUtil.Stem(path);
            var r = new HashSet<Guid>();
            foreach (var p in all)
            {
                if (VersionUtil.Stem(p) == stem || !File.Exists(p)) continue;
                try { r.UnionWith(Get(p).guids); }
                catch (Exception) { }
            }
            return r;
        }

        /// <summary>候補（新しい順）から、path の更新版を選ぶ。なければ null</summary>
        public static string PickUpdate(string path, List<string> cands, IEnumerable<string> all)
        {
            // 今のファイルが見つからないときは、名前だけで選ぶ
            if (!File.Exists(path)) return cands.FirstOrDefault(f => !ZipUtil.IsSibling(path, f));
            if (cands.Count == 0) return null;
            Dictionary<Guid, ulong> cur;
            try { cur = ToMap(Get(path)); }
            catch (Exception) { return null; }
            var shared = SharedWith(path, all);
            string best = null;
            int most = -1;
            foreach (var f in cands)
            {
                if (best != null && VersionUtil.IsNewer(best, f)) break;
                try
                {
                    // 同じ版が 2 つ以上あるとき（1 つの zip にアバター別で入っているなど）は、今のものに一番近い方
                    var map = ToMap(Get(f));
                    int kept = map.Keys.Count(cur.ContainsKey);
                    if (kept > most && SameProduct(cur, map, shared)) { best = f; most = kept; }
                }
                catch (Exception) { /* 読めないファイルは飛ばす */ }
            }
            return best;
        }

        public static Dictionary<Guid, ulong> ToMap(Cand c)
        {
            var d = new Dictionary<Guid, ulong>(c.guids.Length);
            for (int k = 0; k < c.guids.Length; k++) d[c.guids[k]] = c.hashes[k];
            return d;
        }

        static void SaveKnown()
        {
            lock (fileLock)
            {
                try
                {
                    var cands = Known().Values.ToList();
                    Directory.CreateDirectory(Path.GetDirectoryName(CachePath));
                    var tmp = CachePath + ".tmp";
                    using (var bw = new BinaryWriter(File.Create(tmp), Encoding.UTF8))
                    {
                        bw.Write(1);
                        bw.Write(cands.Count);
                        foreach (var c in cands)
                        {
                            bw.Write(c.path); bw.Write(c.size); bw.Write(c.ticks);
                            bw.Write(c.guids.Length);
                            for (int k = 0; k < c.guids.Length; k++) { bw.Write(c.guids[k].ToByteArray()); bw.Write(c.hashes[k]); }
                        }
                    }
                    if (File.Exists(CachePath)) File.Delete(CachePath);
                    File.Move(tmp, CachePath);
                }
                catch (Exception) { }
            }
        }
    }

    // ================================================================== プロジェクト内のフォルダを選ぶ画面
    internal class ProjectPickWindow : EditorWindow
    {
        public class Pick
        {
            public string[] assetPaths;
            public string name;
            public string origin = "";   // 見つかった元のファイル（zip の中ならその zip）。更新版を探す場所に使う
        }

        /// <summary>
        /// 元のパッケージのファイルだけでは動かないツール。一致したフォルダを丸ごと入れる。
        /// MochiFitter: 元がベリル対応の衣装を別アバターに合わせるとき、ベリル本体のフォルダが必要になる。
        /// </summary>
        static readonly string[] WholeFolderTools = { "mochifitter" };

        static bool NeedsWholeFolders(string originalName)
        {
            var stem = VersionUtil.Stem(originalName);
            return WholeFolderTools.Any(t => stem.StartsWith(t));
        }

        class Node
        {
            public string dir, assetPath, name, exportName;
            public string pkgName, matchFrom;   // 書き出す名前（元のファイルが見つかればその名前）
            public int match = -1;              // 一致した元のパッケージ（OriginIndex.Cands の番号）
            public int baseMatch = -1;          // まとめる前に一致していた元のパッケージ（MochiFitter のベリルなど）
            public bool groupMain;              // 丸ごと入れるツールの本体フォルダ
            public bool nameEdited, matched;
            public volatile bool scanned;
            public Guid[] guids;
            public HashSet<Guid> code;          // スクリプト・シェーダーのファイル
            public ulong[] hashes;              // モデル入りのフォルダは重いので計算しない（null）
            public int kind;        // 0 その他 / 1 モデル入り / 2 ツール・シェーダー / 3 アニメ・設定
            public long bytes;
            public bool on, open, hasSub;
            public List<Node> children;
        }

        static readonly HashSet<string> ModelExt = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { ".fbx", ".obj", ".blend", ".dae", ".vrm", ".glb", ".gltf", ".3ds", ".max", ".ma", ".mb" };
        static readonly HashSet<string> CodeExt = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { ".cs", ".dll", ".asmdef", ".shader", ".cginc", ".hlsl", ".shadergraph", ".compute", ".uss", ".uxml" };
        static readonly HashSet<string> AnimExt = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { ".anim", ".controller", ".overridecontroller", ".mask", ".playable", ".asset" };

        List<Node> roots;
        Action<List<Pick>> done;
        Vector2 scroll;
        string watch;
        List<string> extras;
        bool hasSearch;
        double lastRepaint;

        public static void Show(string watch, List<string> extras, Action<List<Pick>> done)
        {
            // 2 つ開くと、先に開いた方が探した結果とずれるので、開いていたものは閉じる
            foreach (var old in Resources.FindObjectsOfTypeAll<ProjectPickWindow>()) old.Close();
            var list = new List<Node>();
            try
            {
                var dirs = Directory.GetDirectories(Application.dataPath)
                    .OrderBy(d => Path.GetFileName(d), StringComparer.OrdinalIgnoreCase).ToList();
                for (int i = 0; i < dirs.Count; i++)
                {
                    var name = Path.GetFileName(dirs[i]);
                    if (Hidden(name) || name == "PackageBundler") continue;   // このツール自身は「このツール自身もまとめに入れる」で扱う
                    EditorUtility.DisplayProgressBar(Txt.Tr("proj_title"), name, (float)i / dirs.Count);
                    list.Add(MakeNode(dirs[i], "Assets/" + name, name, name));
                }
            }
            catch (Exception) { }
            finally { EditorUtility.ClearProgressBar(); }

            if (list.Count == 0)
            {
                EditorUtility.DisplayDialog(Txt.Tr("dlg_title"), Txt.Tr("proj_none"), Txt.Tr("dlg_ok"));
                return;
            }
            var w = CreateInstance<ProjectPickWindow>();
            w.titleContent = new GUIContent(Txt.Tr("proj_title"));
            w.roots = list;
            w.done = done;
            w.watch = watch;
            w.extras = extras;
            w.minSize = new Vector2(820, 240 + 22 * Math.Min(list.Count, 14));
            w.hasSearch = (!string.IsNullOrEmpty(watch) && Directory.Exists(watch)) || extras.Count > 0;
            if (w.hasSearch) OriginIndex.Start(watch, extras);
            foreach (var n in list) ScanAsync(n);
            w.maxSize = new Vector2(1000, 1000);
            w.ShowUtility();
        }

        static bool Hidden(string name)
        {
            return name.StartsWith(".") || name.EndsWith("~");
        }

        // 中身で判定する: モデルが入っていればアバター・衣装類、なければツール・シェーダーやアニメ・設定
        static Node MakeNode(string dir, string assetPath, string name, string exportName)
        {
            var n = new Node { dir = dir, assetPath = assetPath, name = name, exportName = exportName, pkgName = exportName };
            bool model = false, code = false, anim = false, editor = false;
            try
            {
                foreach (var f in new DirectoryInfo(dir).EnumerateFiles("*", SearchOption.AllDirectories))
                {
                    var ext = f.Extension;
                    if (ext.Equals(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                    n.bytes += f.Length;
                    if (ModelExt.Contains(ext)) model = true;
                    else if (CodeExt.Contains(ext)) code = true;
                    else if (AnimExt.Contains(ext)) anim = true;
                    // エディタ用のスクリプト（Editor フォルダの .cs、.asmdef、.dll）はツールの目印
                    if (!editor)
                    {
                        if (ext.Equals(".asmdef", StringComparison.OrdinalIgnoreCase) || ext.Equals(".dll", StringComparison.OrdinalIgnoreCase)) editor = true;
                        else if (ext.Equals(".cs", StringComparison.OrdinalIgnoreCase))
                        {
                            var rel = f.FullName.Replace('\\', '/');
                            if (rel.IndexOf("/Editor/", StringComparison.OrdinalIgnoreCase) >= 0) editor = true;
                        }
                    }
                }
                n.hasSub = Directory.EnumerateDirectories(dir).Any(d => !Hidden(Path.GetFileName(d)));
            }
            catch (Exception) { }
            n.kind = editor ? 2 : model ? 1 : code ? 2 : anim ? 3 : 0;
            n.on = n.kind == 2 || n.kind == 3;
            return n;
        }

        void LoadChildren(Node n)
        {
            n.children = new List<Node>();
            try
            {
                foreach (var d in Directory.GetDirectories(n.dir).OrderBy(x => Path.GetFileName(x), StringComparer.OrdinalIgnoreCase))
                {
                    var name = Path.GetFileName(d);
                    if (Hidden(name)) continue;
                    var c = MakeNode(d, n.assetPath + "/" + name, name, n.name + "_" + name);
                    n.children.Add(c);
                    ScanAsync(c);
                }
            }
            catch (Exception) { }
        }

        // フォルダ内のファイルの GUID（.meta から）と中身のハッシュを裏で集める
        static void ScanAsync(Node n)
        {
            System.Threading.Tasks.Task.Run(() =>
            {
                var guids = new List<Guid>();
                var hashes = new List<ulong>();
                var code = new HashSet<Guid>();
                bool hash = n.kind != 1;
                try
                {
                    foreach (var f in Directory.EnumerateFiles(n.dir, "*", SearchOption.AllDirectories))
                    {
                        if (f.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                        var meta = f + ".meta";
                        if (!File.Exists(meta)) continue;
                        Guid g = Guid.Empty;
                        foreach (var line in File.ReadLines(meta).Take(4))
                        {
                            var t = line.Trim();
                            if (t.StartsWith("guid:") && Guid.TryParseExact(t.Substring(5).Trim(), "N", out g)) break;
                        }
                        if (g == Guid.Empty) continue;
                        ulong h = 0;
                        if (hash)
                        {
                            // ほかのアプリが開いていて読めないファイルがあっても、残りは調べる
                            try { h = OriginIndex.HashFile(f); }
                            catch (IOException) { continue; }
                            catch (UnauthorizedAccessException) { continue; }
                        }
                        guids.Add(g);
                        if (hash) hashes.Add(h);
                        if (CodeExt.Contains(Path.GetExtension(f))) code.Add(g);
                    }
                }
                catch (Exception) { }
                n.code = code;
                n.guids = guids.ToArray();
                n.hashes = hash ? hashes.ToArray() : null;
                n.scanned = true;
            });
        }

        // 元のファイル探しが終わったら、各フォルダにいちばん合う元のファイル名を付ける
        void Match(Node n)
        {
            n.matched = true;
            if (n.guids == null || n.guids.Length == 0) return;
            var overlap = new Dictionary<int, int>();
            var equal = new Dictionary<int, int>();
            var inv = OriginIndex.Inv;
            for (int k = 0; k < n.guids.Length; k++)
            {
                List<KeyValuePair<int, ulong>> hits;
                if (!inv.TryGetValue(n.guids[k], out hits)) continue;
                foreach (var h in hits)
                {
                    int c;
                    overlap.TryGetValue(h.Key, out c); overlap[h.Key] = c + 1;
                    if (n.hashes != null && n.hashes[k] == h.Value) { equal.TryGetValue(h.Key, out c); equal[h.Key] = c + 1; }
                }
            }
            if (n.hashes == null) CompareTied(overlap, equal);
            int best = -1, bestEq = -1, bestOv = -1;
            foreach (var kv in overlap)
            {
                int eq; equal.TryGetValue(kv.Key, out eq);
                // 中身を比べられるフォルダは、元のパッケージと同じファイルが 1 つでも違えば別物とみなす
                // （古い版が入っているのに新しい版の名前が付くと、更新版のお知らせが出なくなるため）
                if (n.hashes != null && eq < kv.Value) continue;
                bool better = eq > bestEq || (eq == bestEq && kv.Value > bestOv)
                    || (eq == bestEq && kv.Value == bestOv && best >= 0
                        && VersionUtil.IsNewer(OriginIndex.Cands[kv.Key].path, OriginIndex.Cands[best].path));
                if (better) { best = kv.Key; bestEq = eq; bestOv = kv.Value; }
            }
            if (best < 0) return;
            var cand = OriginIndex.Cands[best];
            // ツールが作ったメッシュなどが増えていても、元のパッケージのファイルが半分以上あれば一致とする。
            // MochiFitter のように複数のフォルダに分かれて入るものは、フォルダの半分以上が元のパッケージ由来なら一致とする
            bool coversOriginal = bestOv * 2 >= cand.guids.Length;
            bool mostlyOriginal = bestOv * 2 >= n.guids.Length;
            if (!coversOriginal && !mostlyOriginal) return;
            // 1 つのフォルダに別のパッケージやスクリプトも入っているときは、一致したパッケージのファイルだけにすると
            // 残りが抜けてしまうので、フォルダを丸ごと登録する
            if (!NeedsWholeFolders(OriginIndex.DisplayName(cand)))
            {
                var own = new HashSet<Guid>(cand.guids);
                if (n.guids.Any(g => !own.Contains(g) && (inv.ContainsKey(g) || (n.code != null && n.code.Contains(g))))) return;
            }
            n.match = best;
            n.matchFrom = cand.path;
            if (!n.nameEdited) n.pkgName = OriginIndex.DisplayName(cand);
        }

        /// <summary>
        /// モデル入りのフォルダは全部の中身を比べると重いので、同じくらい合うパッケージ（v1.0 と v1.1 など）が
        /// 2 つ以上あるときに、その間で中身が違うファイルだけを比べる（古い版が、新しい版の名前で登録されないように）
        /// </summary>
        static void CompareTied(Dictionary<int, int> overlap, Dictionary<int, int> equal)
        {
            if (overlap.Count < 2) return;
            int top = overlap.Values.Max();
            var tied = overlap.Where(x => x.Value == top).Select(x => x.Key).ToList();
            if (tied.Count < 2) return;
            var maps = tied.ToDictionary(i => i, i => OriginIndex.ToMap(OriginIndex.Cands[i]));
            var differ = new List<FileInfo>();
            var ids = new Dictionary<string, Guid>();
            foreach (var g in maps[tied[0]].Keys)
            {
                ulong first = maps[tied[0]][g], other;
                if (!tied.Any(i => maps[i].TryGetValue(g, out other) && other != first)) continue;
                var ap = AssetDatabase.GUIDToAssetPath(g.ToString("N"));
                if (string.IsNullOrEmpty(ap) || !File.Exists(ap)) continue;
                var fi = new FileInfo(ap);
                differ.Add(fi); ids[fi.FullName] = g;
            }
            foreach (var fi in differ.OrderBy(x => x.Length).Take(20))   // 小さいものから。多いときも、待たせない
            {
                ulong h;
                try { h = OriginIndex.HashFile(fi.FullName); } catch (Exception) { continue; }
                foreach (var i in tied)
                {
                    ulong v; int c;
                    if (!maps[i].TryGetValue(ids[fi.FullName], out v) || v != h) continue;
                    equal.TryGetValue(i, out c); equal[i] = c + 1;
                }
            }
        }

        void OnEnable() { EditorApplication.update += Tick; }
        void OnDisable() { EditorApplication.update -= Tick; }

        void Tick()
        {
            if (roots == null) return;
            // 前の探し物が残っている間に場所を変えて開いたときは、終わってから探し直す
            if (hasSearch && !OriginIndex.Running && (!OriginIndex.Done || OriginIndex.Watch != watch)) OriginIndex.Start(watch, extras);
            bool changed = false;
            if (OriginIndex.Done && OriginIndex.Watch == watch)
            {
                foreach (var n in roots)
                {
                    if (n.scanned && !n.matched) { Match(n); changed = true; }
                    if (n.children == null) continue;
                    foreach (var c in n.children)
                        if (c.scanned && !c.matched) { Match(c); changed = true; }
                }
            }
            if (changed) { UnifyWholeGroups(); SyncWholeGroups(); }
            if (changed || (OriginIndex.Running && EditorApplication.timeSinceStartup - lastRepaint > 0.3))
            {
                lastRepaint = EditorApplication.timeSinceStartup;
                Repaint();
            }
        }

        static string KindLabel(int kind)
        {
            return Txt.Tr(kind == 1 ? "proj_kind_model" : kind == 2 ? "proj_kind_code" : kind == 3 ? "proj_kind_anim" : "proj_kind_other");
        }

        static string SizeLabel(long bytes)
        {
            double mb = bytes / (1024.0 * 1024.0);
            return mb >= 1024 ? (mb / 1024).ToString("0.0") + " GB" : mb.ToString("0.0") + " MB";
        }

        void DrawNode(Node n, int depth, bool parentOn)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(8 + depth * 22);
                if (depth == 0 && n.hasSub)
                {
                    if (GUILayout.Button(n.open ? "－" : "＋", EditorStyles.label, GUILayout.Width(18)))
                    {
                        n.open = !n.open;
                        if (n.open && n.children == null) LoadChildren(n);
                    }
                }
                else GUILayout.Space(22);

                if (parentOn)
                {
                    // 親フォルダごと登録するので、中のフォルダは選べない
                    GUI.enabled = false;
                    EditorGUILayout.ToggleLeft(n.name, true, GUILayout.MinWidth(180));
                    GUI.enabled = true;
                }
                else
                {
                    bool v = EditorGUILayout.ToggleLeft(n.name, n.on, GUILayout.MinWidth(180));
                    if (v != n.on)
                    {
                        n.on = v;
                        // MochiFitter など丸ごと入れるツールは、一致したフォルダ（ベリルなど）も一緒にオン・オフする
                        if (IsWholeGroup(n)) foreach (var m in AllNodes()) if (m.match == n.match) m.on = v;
                    }
                }

                GUILayout.FlexibleSpace();
                if (!parentOn)
                {
                    GUI.enabled = n.on;
                    var edited = EditorGUILayout.TextField(new GUIContent("", Txt.Tr("tip_proj_name")), n.pkgName, GUILayout.Width(220));
                    if (edited != n.pkgName) { n.pkgName = edited; n.nameEdited = true; }
                    GUI.enabled = true;
                    var mark = n.matchFrom != null && !n.nameEdited
                        ? new GUIContent(Txt.Tr("proj_auto"), Txt.F("proj_from", n.matchFrom))
                        : hasSearch && !n.matched ? new GUIContent(Txt.Tr("proj_row_wait")) : new GUIContent("");
                    GUILayout.Label(mark, EditorStyles.miniLabel, GUILayout.Width(52));
                }
                else GUILayout.Space(276);
                GUILayout.Label(KindLabel(n.kind), EditorStyles.miniLabel, GUILayout.Width(120));
                GUILayout.Label(SizeLabel(n.bytes), EditorStyles.miniLabel, GUILayout.Width(70));
            }
            if (depth == 0 && n.open && n.children != null)
                foreach (var c in n.children) DrawNode(c, 1, n.on);
        }

        static string PkgName(Node n)
        {
            var name = (n.pkgName ?? "").Trim();
            return name.Length > 0 ? name : n.exportName;
        }

        static string RemainingText()
        {
            if (OriginIndex.Total == 0) return Txt.Tr("proj_eta_list");
            double r = OriginIndex.Remaining();
            return r < 0 ? Txt.Tr("proj_eta_calc") : EtaText(r);
        }

        internal static string EtaText(double r)
        {
            if (r < 5) return Txt.Tr("proj_eta_soon");
            var t = TimeSpan.FromSeconds(r);
            string time = PopL10n.Current == PopLang.En
                ? (t.TotalMinutes >= 1 ? string.Format("{0}m {1}s", (int)t.TotalMinutes, t.Seconds) : string.Format("{0}s", (int)t.TotalSeconds))
                : (t.TotalMinutes >= 1 ? string.Format("{0}分{1}秒", (int)t.TotalMinutes, t.Seconds) : string.Format("{0}秒", (int)t.TotalSeconds));
            return Txt.F("proj_eta", time);
        }

        string StatusText()
        {
            if (!hasSearch) return Txt.Tr("proj_status_none");
            if ((!OriginIndex.Done || OriginIndex.Watch != watch) && OriginIndex.Total == 0)
                return Txt.Tr("proj_status_list");
            if (!OriginIndex.Done || OriginIndex.Watch != watch)
                return Txt.F("proj_status_run", OriginIndex.Finished, OriginIndex.Total, SizeLabel(System.Threading.Interlocked.Read(ref OriginIndex.BytesRead)));
            var t = TimeSpan.FromSeconds(OriginIndex.Seconds);
            var time = t.TotalMinutes >= 1 ? string.Format("{0}分{1}秒", (int)t.TotalMinutes, t.Seconds) : string.Format("{0:0.0}秒", t.TotalSeconds);
            if (PopL10n.Current == PopLang.En) time = t.TotalMinutes >= 1 ? string.Format("{0}m {1}s", (int)t.TotalMinutes, t.Seconds) : string.Format("{0:0.0}s", t.TotalSeconds);
            return Txt.F("proj_status_done", OriginIndex.Total, time, OriginIndex.NewlyRead, SizeLabel(System.Threading.Interlocked.Read(ref OriginIndex.BytesRead)));
        }

        IEnumerable<Node> AllNodes()
        {
            foreach (var n in roots)
            {
                yield return n;
                if (n.children != null) foreach (var c in n.children) yield return c;
            }
        }

        IEnumerable<Node> SelectedNodes()
        {
            foreach (var n in roots)
            {
                if (n.on) { yield return n; continue; }
                if (n.children == null) continue;
                foreach (var c in n.children) if (c.on) yield return c;
            }
        }

        List<Pick> Collect()
        {
            var picks = new List<Pick>();
            var groups = new Dictionary<int, Pick>();
            foreach (var n in SelectedNodes())
            {
                if (n.match < 0 || n.match >= OriginIndex.Cands.Count)
                {
                    picks.Add(new Pick { assetPaths = new[] { n.assetPath }, name = PkgName(n) });
                    continue;
                }
                if (groups.ContainsKey(n.match)) continue;
                var cand = OriginIndex.Cands[n.match];
                var paths = new List<string>();
                if (NeedsWholeFolders(OriginIndex.DisplayName(cand)))
                {
                    // MochiFitter: 本体のフォルダは元のパッケージに入っていたファイルだけ（あとから入れた変換プロファイルや
                    // 作ったメッシュは入れない）。ベリルなど一緒に入るフォルダは丸ごと入れる
                    var fams = AllNodes().Where(m => m.match == n.match).ToList();
                    var orig = new HashSet<Guid>();
                    foreach (var m in fams)
                    {
                        int ci = m.baseMatch >= 0 ? m.baseMatch : m.match;
                        if (ci >= 0 && ci < OriginIndex.Cands.Count) foreach (var g in OriginIndex.Cands[ci].guids) orig.Add(g);
                    }
                    var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var m in fams.Where(x => !x.groupMain))
                        if (!paths.Any(x => m.assetPath.StartsWith(x + "/") || m.assetPath == x) && seen.Add(m.assetPath))
                            paths.Add(m.assetPath);
                    foreach (var m in fams.Where(x => x.groupMain))
                    {
                        foreach (var g in orig)
                        {
                            var ap = AssetDatabase.GUIDToAssetPath(g.ToString("N"));
                            if (string.IsNullOrEmpty(ap) || !File.Exists(ap)) continue;
                            if (!ap.StartsWith(m.assetPath + "/")) continue;
                            if (paths.Any(x => ap.StartsWith(x + "/"))) continue;   // 丸ごと入れるフォルダの中なら不要
                            if (seen.Add(ap)) paths.Add(ap);
                        }
                    }
                    if (paths.Count == 0) paths.Add(n.assetPath);
                }
                else
                {
                    // 元のパッケージに入っていたファイルだけ（ツールが作ったメッシュなどは入れない）
                    foreach (var g in cand.guids)
                    {
                        var ap = AssetDatabase.GUIDToAssetPath(g.ToString("N"));
                        if (!string.IsNullOrEmpty(ap) && File.Exists(ap)) paths.Add(ap);
                    }
                    if (paths.Count == 0) paths.Add(n.assetPath);
                }
                var pick = new Pick { assetPaths = paths.ToArray(), name = PkgName(n),
                    origin = ZipUtil.IsRef(cand.path) ? ZipUtil.ZipOf(cand.path) : cand.path };
                groups[n.match] = pick;
                picks.Add(pick);
            }
            // 同じ名前が重なったら番号を付ける（上書きしないように）
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in picks)
            {
                var name = p.name; int k = 2;
                while (!used.Add(name)) name = p.name + "_" + k++;
                p.name = name;
            }
            return picks;
        }

        static bool IsWholeGroup(Node n)
        {
            return n.match >= 0 && n.match < OriginIndex.Cands.Count && NeedsWholeFolders(OriginIndex.DisplayName(OriginIndex.Cands[n.match]));
        }

        // 丸ごと入れるツールのフォルダがどれか 1 つでもオンなら、同じツールのフォルダを全部オンにする
        /// <summary>
        /// MochiFitter のように複数のフォルダに分かれて入るツールは、ツール本体のフォルダに合わせて 1 つにまとめる。
        /// （ベリルのフォルダはどの版でも同じなので新しい版に一致しやすいが、名前は本体の版にそろえる）
        /// </summary>
        void UnifyWholeGroups()
        {
            var fam = AllNodes().Where(IsWholeGroup).ToList();
            if (fam.Count == 0) return;
            var main = fam.Where(x => x.kind == 2).OrderByDescending(x => x.guids != null ? x.guids.Length : 0).FirstOrDefault()
                ?? fam.OrderByDescending(x => x.guids != null ? x.guids.Length : 0).First();
            foreach (var m in fam)
            {
                if (m.baseMatch < 0) m.baseMatch = m.match;
                m.groupMain = m == main;
                if (m == main || m.match == main.match) continue;
                m.match = main.match;
                m.matchFrom = main.matchFrom;
                if (!m.nameEdited) m.pkgName = main.pkgName;
            }
        }

        void SyncWholeGroups()
        {
            var nodes = AllNodes().ToList();
            foreach (var g in nodes.Where(IsWholeGroup).GroupBy(x => x.match))
                if (g.Any(x => x.on)) foreach (var m in g) m.on = true;
        }

        bool Ready()
        {
            if (!hasSearch) return true;
            if (!OriginIndex.Done || OriginIndex.Watch != watch) return false;
            return SelectedNodes().All(n => n.matched);
        }

        void OnGUI()
        {
            if (roots == null) { Close(); return; }
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField(Txt.Tr("proj_msg"), EditorStyles.wordWrappedLabel);
            EditorGUILayout.Space(2);
            if (hasSearch && !Ready())
            {
                // 探している間は、上に目立つ帯とバーを出す（名前とチェックはまだ入っていない）
                var box = EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUI.DrawRect(box, new Color(1f, 0.55f, 0.24f, 0.18f));
                var big = new GUIStyle(EditorStyles.boldLabel) { fontSize = 13, wordWrap = true };
                GUILayout.Label(Txt.Tr("proj_searching_head"), big);
                GUILayout.Label(StatusText(), EditorStyles.wordWrappedMiniLabel);
                GUILayout.Label(RemainingText(), EditorStyles.miniBoldLabel);
                float frac = OriginIndex.Total > 0 ? (float)OriginIndex.Finished / OriginIndex.Total : 0f;
                var bar = GUILayoutUtility.GetRect(10, 16, GUILayout.ExpandWidth(true));
                EditorGUI.ProgressBar(bar, frac, OriginIndex.Total > 0 ? OriginIndex.Finished + " / " + OriginIndex.Total : "…");
                EditorGUILayout.EndVertical();
            }
            else EditorGUILayout.LabelField(StatusText(), EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space(4);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(48);
                GUILayout.Label(Txt.Tr("proj_col_folder"), EditorStyles.miniBoldLabel, GUILayout.MinWidth(180));
                GUILayout.FlexibleSpace();
                GUILayout.Label(new GUIContent(Txt.Tr("proj_col_name"), Txt.Tr("tip_proj_name")), EditorStyles.miniBoldLabel, GUILayout.Width(276));
                GUILayout.Space(194);
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var n in roots) DrawNode(n, 0, false);
            EditorGUILayout.EndScrollView();
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField(Txt.Tr("proj_note"), EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space(4);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(Txt.Tr("dlg_cancel"), GUILayout.Width(110))) { done = null; Close(); }
                bool ready = Ready();
                // 数えるだけ（パスを集めるのは押したときだけ。毎フレームやると重い）
                var sel = ready ? SelectedNodes().ToList() : new List<Node>();
                int count = sel.Count(x => x.match < 0) + sel.Where(x => x.match >= 0).Select(x => x.match).Distinct().Count();
                GUI.enabled = ready && count > 0;
                var label = ready ? Txt.Tr("btn_add") + " (" + count + ")" : Txt.Tr("proj_wait");
                if (GUILayout.Button(label, GUILayout.Width(ready ? 130 : 220)))
                {
                    var picks = Collect();
                    var cb = done; done = null;
                    Close();
                    if (cb != null) cb(picks);
                }
                GUI.enabled = true;
            }
            EditorGUILayout.Space(6);
        }
    }

    internal static class VersionUtil
    {
        /// <summary>拡張子を除いたファイル名。zip の中の名前に変な文字があっても例外にならないよう、Path は使わない</summary>
        static string NameOnly(string p)
        {
            p = p ?? "";
            int i = Math.Max(p.LastIndexOf('/'), p.LastIndexOf('\\'));
            var n = i >= 0 ? p.Substring(i + 1) : p;
            int d = n.LastIndexOf('.');
            return d > 0 ? n.Substring(0, d) : n;
        }

        static string Clean(string path)
        {
            string n;
            if (ZipUtil.IsRef(path))
            {
                // zip の中のファイル名に番号がなければ（例: MochiFitter80r.zip の中の MochiFitter.unitypackage）、zip の名前を使う
                n = NameOnly(ZipUtil.EntryOf(path));
                if (!Regex.IsMatch(n, @"\d")) n = NameOnly(ZipUtil.ZipOf(path));
            }
            else
            {
                n = NameOnly(path);
                // zip から取り出したものは、zip の名前のフォルダに入っている。番号がなければその名前を使う
                if (!Regex.IsMatch(n, @"\d") && ZipUtil.IsExtracted(path) && !ZipUtil.IsProjectExport(path))
                    n = ZipUtil.ExtractedZipName(path) ?? n;
            }
            return Regex.Replace(n, @"\s*\(\d+\)$", "");
        }

        public static string Stem(string path)
        {
            var n = Clean(path).ToLowerInvariant();
            n = Regex.Replace(n, @"v?\d+", "");
            n = Regex.Replace(n, @"[^\p{L}\p{N}]+", "");
            return n;
        }

        static long[] Version(string path)
        {
            return Regex.Matches(Clean(path), @"\d+").Cast<Match>()
                .Select(m => { long v; return long.TryParse(m.Value, out v) ? v : 0; })
                .ToArray();
        }

        static int Compare(long[] a, long[] b)
        {
            int len = Math.Max(a.Length, b.Length);
            for (int i = 0; i < len; i++)
            {
                long x = i < a.Length ? a[i] : 0;
                long y = i < b.Length ? b[i] : 0;
                if (x != y) return x.CompareTo(y);
            }
            return 0;
        }

        public static bool HasNumber(string path) { return Version(path).Length > 0; }

        /// <summary>表示用の名前（番号がないときは zip の名前）</summary>
        public static string Label(string path) { return Clean(path) + Inner(path); }

        /// <summary>更新のお知らせの 1 行。「Pose_v1.0」と「Pose_v1.1」なら、name が「Pose」、change が「Ver.1.0→Ver.1.1」</summary>
        /// <param name="from">入っている方。分からなければ null</param>
        public static void Describe(string from, string to, out string name, out string change)
        {
            string b = Clean(to), a = from != null ? Clean(from) : null;
            List<Match> y = Numbers(b), x = a != null ? Numbers(a) : new List<Match>();
            // 名前にも番号が入っていることがあるので（Dress_01_v1.2 など）、違っている番号をバージョンとみなす
            // 日付も付いているときは、日付でない方を優先する
            int k;
            int both = Math.Min(x.Count, y.Count);
            if (x.Count == 0) k = y.Count - 1;
            else
            {
                var differ = Enumerable.Range(0, both).Where(i => Number(x[i]) != Number(y[i])).ToList();
                k = differ.Count == 0 ? Math.Max(0, both - 1) : differ.Where(i => !IsDate(y[i].Value)).DefaultIfEmpty(differ[0]).First();
            }
            if (y.Count == 0 || (x.Count > 0 && Number(x[k]) == Number(y[k])))
            {
                // 番号では違いを表せない。同じ名前なら日付、違う名前なら名前を並べる
                name = b + Inner(to);
                if (a == null) change = "";
                else if (a == b) change = Day(from) + "→" + Day(to);
                else { name = a + Inner(from); change = "→" + b + Inner(to); }
                return;
            }
            var head = Regex.Replace(b.Substring(0, y[k].Index), @"[\s_\-.]+$", "");
            head = Regex.Replace(head, @"(?<![A-Za-z])(?i:version|ver|v)$|(?<=[a-z0-9])V(?:er)?$", "");
            var tail = b.Substring(y[k].Index + y[k].Length);
            char[] sep = { ' ', '_', '-', '.', '　' };
            // 版と一緒に変わる日付は、名前に残さない
            if (a != null)
            {
                MatchEvaluator drop = m => a.Contains(m.Value) ? m.Value : "";
                head = Regex.Replace(head, DatePattern, drop);
                tail = Regex.Replace(tail, DatePattern, drop);
            }
            name = (head.Trim(sep) + " " + tail.Trim(sep)).Trim();
            if (name.Length == 0) name = b;   // 番号だけの名前
            name += Inner(to);
            change = from == null ? "Ver." + Number(y[k]) : "Ver." + (x.Count > 0 ? Number(x[k]) : "?") + "→Ver." + Number(y[k]);
        }

        const string DatePattern = @"(?<!\d)20\d{6}(?!\d)";
        static bool IsDate(string number) { return Regex.IsMatch(number, "^" + DatePattern + "$"); }

        // 番号のかたまり（1.2.3、1_2、75r など）。後ろに付いた日付は別のかたまりにする
        static List<Match> Numbers(string n) { return Regex.Matches(n, @"\d+(?:[._](?!20\d{6}(?!\d))\d+)*(?:[A-Za-z](?![A-Za-z]))?").Cast<Match>().ToList(); }
        static string Number(Match m) { return m.Value.Replace('_', '.'); }
        static string Day(string path)
        {
            var t = ZipUtil.TimeOf(path);
            return t == DateTime.MinValue ? "?" : t.ToLocalTime().ToString("yyyy/MM/dd");
        }

        /// <summary>一覧の行に出す名前</summary>
        public static string RowName(string path) { return Path.GetFileNameWithoutExtension(path) + Inner(path); }

        static string Inner(string path)
        {
            var inner = ZipUtil.InnerFolder(path);
            return inner.Length > 0 ? " (" + inner + ")" : "";
        }

        public static bool IsNewer(string candidate, string current)
        {
            var a = Version(candidate);
            var b = Version(current);
            if (a.Length > 0 && b.Length > 0) return Compare(a, b) > 0;
            // 今のものに番号がない（プロジェクトから追加してフォルダ名で登録したなど）ときは、
            // 番号付きの同じ名前のファイルを更新版の候補にする
            if (a.Length > 0 && b.Length == 0) return true;
            if (a.Length == 0 && b.Length > 0) return false;
            var ta = ZipUtil.TimeOf(candidate);
            var tb = ZipUtil.TimeOf(current);
            return ta > tb;
        }
    }

    // ================================================================== 日本語フォント
    /// <summary>
    /// Unity 標準フォントには漢字がなく、一部が中国語フォントで代替表示されてしまうため、Windows の日本語フォントを使う。
    ///
    /// Font をそのまま渡すと、Unity が 1024x1024 の文字画像（1 枚に 80 文字ほど）を自動で作る。入りきらない文字は 2 枚目以降に
    /// 入るが、Unity が消えないように守るのは 1 枚目だけなので、シーンを開いたり再生したりすると 2 枚目以降が消えて文字が化ける。
    /// そこで大きな文字画像を 1 枚自分で作り、増えた分も含めて全部守る。壊れていたら作り直す。
    /// </summary>
    [InitializeOnLoad]
    internal static class JaFont
    {
        // 上から順に試す
        static readonly string[] Files =
        {
            "meiryo.ttc", "yugothm.ttc", "yugothr.ttc", "biz-udgothicr.ttc", "msgothic.ttc",
        };
        const string Probe = "日本語版漢字表示プリセットかなカナAa1";

        static Font font;
        static FontAsset asset;
        static readonly List<VisualElement> roots = new List<VisualElement>();

        static JaFont()
        {
            EditorApplication.playModeStateChanged += _ => EditorApplication.delayCall += Check;
            UnityEditor.SceneManagement.EditorSceneManager.sceneOpened += (s, m) => EditorApplication.delayCall += Check;
            UnityEditor.SceneManagement.EditorSceneManager.newSceneCreated += (s, a, b) => EditorApplication.delayCall += Check;
            AssemblyReloadEvents.beforeAssemblyReload += Release;   // 残すと再コンパイルのたびに溜まっていく
        }

        public static void Apply(VisualElement root)
        {
            roots.RemoveAll(r => r == null || r.panel == null);
            if (!roots.Contains(root)) roots.Add(root);
            if (!Healthy()) Rebuild();
            Set(root);
        }

        /// <summary>文字画像が消えていないか確かめて、消えていたら作り直す</summary>
        public static void Check()
        {
            roots.RemoveAll(r => r == null || r.panel == null);
            if (roots.Count == 0) return;
            if (Healthy()) { Protect(); return; }
            Rebuild();
            foreach (var r in roots) Set(r);
        }

        static void Set(VisualElement root)
        {
            // 使えるフォントがなければ Unity 標準フォントのまま（文字が消えないように）
            if (asset != null) root.style.unityFontDefinition = FontDefinition.FromSDFFont(asset);
            else root.style.unityFontDefinition = StyleKeyword.Null;
        }

        static bool Healthy()
        {
            if (font == null || asset == null || asset.material == null) return false;
            var tex = asset.atlasTextures;
            return tex != null && tex.Length > 0 && tex[0] != null && !Broken(tex);
        }

        static bool Broken(Texture2D[] tex)
        {
            // 使っている枚数は atlasTextureCount。配列の余りは最初から空なので見ない
            for (int i = 0; i < asset.atlasTextureCount && i < tex.Length; i++) if (tex[i] == null) return true;
            return false;
        }

        // シーンの切り替えや再生で消されないようにする
        static void Protect()
        {
            if (asset == null) return;
            asset.hideFlags = HideFlags.HideAndDontSave;
            if (asset.material != null) asset.material.hideFlags = HideFlags.HideAndDontSave;
            if (asset.atlasTextures == null) return;
            foreach (var t in asset.atlasTextures) if (t != null) t.hideFlags = HideFlags.HideAndDontSave;
        }

        static void Rebuild()
        {
            Release();
            try
            {
                var paths = Font.GetPathsToOSFonts();
                foreach (var file in Files)
                {
                    var path = paths.FirstOrDefault(x => string.Equals(Path.GetFileName(x), file, StringComparison.OrdinalIgnoreCase));
                    if (path != null && TryFont(path)) return;
                }
            }
            catch (Exception e)
            {
                Release();
                Debug.LogWarning("[PackageBundler] font: " + e.Message);
            }
        }

        static bool TryFont(string path)
        {
            // OS フォントの「名前」ではなく「ファイル」から作ると、UI Toolkit でも使えるフォントデータ付きになる
            font = new Font(path) { hideFlags = HideFlags.HideAndDontSave };
            asset = FontAsset.CreateFontAsset(font, 60, 6, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                4096, 4096, AtlasPopulationMode.Dynamic, true);
            if (asset != null)
            {
                Protect();
                string missing;
                // 日本語を実際に描けるフォントだけを使う。画面の文字は先に全部入れておく
                if (asset.TryAddCharacters(Probe, out missing))
                {
                    asset.TryAddCharacters(new string(Txt.T.Values.SelectMany(v => v).SelectMany(s => s)
                        .Where(c => !char.IsControl(c)).Distinct().ToArray()), out missing);
                    Protect();
                    return true;
                }
            }
            Release();
            return false;
        }

        static void Release()
        {
            if (asset != null)
            {
                var tex = asset.atlasTextures;
                var mat = asset.material;
                UnityEngine.Object.DestroyImmediate(asset);
                if (tex != null) foreach (var t in tex) if (t != null) UnityEngine.Object.DestroyImmediate(t);
                if (mat != null) UnityEngine.Object.DestroyImmediate(mat);
            }
            if (font != null) UnityEngine.Object.DestroyImmediate(font);
            asset = null; font = null;
        }
    }

    // ================================================================== 前の版の記録
    /// <summary>
    /// 一覧に入っていたパッケージの中身（GUID とハッシュ）を版ごとに覚えておく。差し替えて前のファイルが消えたあとも、
    /// 「プロジェクトに入っているのは前の版だ」と中身で確かめるのに使う。
    /// 保存場所: %LOCALAPPDATA%\UnityPackageBundler\versions.bin
    /// </summary>
    internal static class VersionStore
    {
        public class Entry
        {
            public string id, path;
            public long size, ticks;
            public Guid[] guids;
            public ulong[] hashes;
        }

        const int KeepPerSource = 20;
        static readonly object gate = new object();
        static List<Entry> list;
        static long loadedStamp = -1;

        static string FilePath
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "UnityPackageBundler", "versions.bin");
            }
        }

        static bool Same(Entry e, string id, string path, FileInfo fi)
        {
            return e.id == id && e.size == fi.Length && e.ticks == fi.LastWriteTimeUtc.Ticks
                && string.Equals(e.path, path, StringComparison.OrdinalIgnoreCase);
        }

        public static bool Has(string id, string path)
        {
            var fi = new FileInfo(path);
            lock (gate) return Items().Any(e => Same(e, id, path, fi));
        }

        public static void Remember(string id, string path)
        {
            if (!File.Exists(path) || Has(id, path)) return;
            var c = OriginIndex.Get(path);
            lock (gate)
            {
                var items = Items();
                items.Add(new Entry { id = id, path = path, size = c.size, ticks = c.ticks, guids = c.guids, hashes = c.hashes });
                var mine = items.Where(e => e.id == id).ToList();
                for (int i = 0; i < mine.Count - KeepPerSource; i++) items.Remove(mine[i]);
                Save(items);
            }
        }

        /// <summary>同じ行に前に入っていたもの、または名前が同じもの</summary>
        public static List<Entry> Find(string id, string stem)
        {
            lock (gate) return Items().Where(e => e.id == id || (stem.Length >= 2 && VersionUtil.Stem(e.path) == stem)).ToList();
        }

        // 別の Unity が書いた分も拾う
        static List<Entry> Items()
        {
            long stamp = File.Exists(FilePath) ? File.GetLastWriteTimeUtc(FilePath).Ticks : 0;
            if (list != null && stamp == loadedStamp) return list;
            var l = new List<Entry>();
            try
            {
                if (stamp != 0)
                    using (var br = new BinaryReader(File.OpenRead(FilePath), Encoding.UTF8))
                    {
                        if (br.ReadInt32() == 1)
                        {
                            int n = br.ReadInt32();
                            for (int i = 0; i < n; i++)
                            {
                                var e = new Entry { id = br.ReadString(), path = br.ReadString(), size = br.ReadInt64(), ticks = br.ReadInt64() };
                                int m = br.ReadInt32();
                                e.guids = new Guid[m]; e.hashes = new ulong[m];
                                for (int k = 0; k < m; k++) { e.guids[k] = new Guid(br.ReadBytes(16)); e.hashes[k] = br.ReadUInt64(); }
                                l.Add(e);
                            }
                        }
                    }
            }
            catch (Exception) { if (list != null) return list; l.Clear(); }
            list = l; loadedStamp = stamp;
            return list;
        }

        static void Save(List<Entry> items)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                var tmp = FilePath + ".tmp";
                using (var bw = new BinaryWriter(File.Create(tmp), Encoding.UTF8))
                {
                    bw.Write(1);
                    bw.Write(items.Count);
                    foreach (var e in items)
                    {
                        bw.Write(e.id); bw.Write(e.path); bw.Write(e.size); bw.Write(e.ticks);
                        bw.Write(e.guids.Length);
                        for (int k = 0; k < e.guids.Length; k++) { bw.Write(e.guids[k].ToByteArray()); bw.Write(e.hashes[k]); }
                    }
                }
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
                loadedStamp = File.GetLastWriteTimeUtc(FilePath).Ticks;
            }
            catch (Exception) { }
        }
    }

    // ================================================================== このプロジェクトに入れた記録
    /// <summary>
    /// このツールで最後に入れた版をプロジェクトごとに覚えておく（UserSettings/PackageBundlerImports.json）。
    /// 入れたあとにユーザーが手を加えたファイルを「版が違う」と間違えないために使う。
    /// </summary>
    [InitializeOnLoad]
    internal static class ImportLog
    {
        [Serializable] public class Item { public string id = "", path = ""; public long size, ticks; }
        [Serializable] class Data { public string package = ""; public List<Item> items = new List<Item>(); }

        const string PendingKey = "PackageBundler.PendingImport";
        static string FilePath { get { return Path.GetFullPath(Path.Combine(Application.dataPath, "../UserSettings/PackageBundlerImports.json")); } }

        static ImportLog()
        {
            AssetDatabase.importPackageCompleted += Commit;
            AssetDatabase.importPackageCancelled += Forget;
            AssetDatabase.importPackageFailed += (name, error) => Forget(name);
        }

        /// <summary>インポートを始める前に呼ぶ。終わったときに記録し、キャンセルされたら記録しない</summary>
        public static void Begin(string packagePath, IEnumerable<BundlerSource> sources)
        {
            var d = new Data { package = Path.GetFileNameWithoutExtension(packagePath) };
            foreach (var s in sources)
            {
                var fi = new FileInfo(s.path);
                if (fi.Exists) d.items.Add(new Item { id = s.id, path = s.path, size = fi.Length, ticks = fi.LastWriteTimeUtc.Ticks });
            }
            SessionState.SetString(PendingKey, JsonUtility.ToJson(d));
        }

        static Data Pending(string name)
        {
            var json = SessionState.GetString(PendingKey, "");
            if (json.Length == 0) return null;
            var d = JsonUtility.FromJson<Data>(json);
            name = Path.GetFileName(name ?? "");
            if (name.EndsWith(".unitypackage", StringComparison.OrdinalIgnoreCase)) name = Path.GetFileNameWithoutExtension(name);
            return d != null && d.package == name ? d : null;
        }

        static void Forget(string name)
        {
            if (Pending(name) != null) SessionState.EraseString(PendingKey);
        }

        static void Commit(string name)
        {
            var d = Pending(name);
            if (d == null) return;
            SessionState.EraseString(PendingKey);
            try
            {
                var all = Load();
                foreach (var i in d.items) { all.RemoveAll(x => x.id == i.id); all.Add(i); }
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(FilePath, JsonUtility.ToJson(new Data { items = all }, true), Encoding.UTF8);
                UnityPackageBundler.ClearFresh(d.items.Select(x => x.id));
            }
            catch (Exception e) { Debug.LogWarning("[PackageBundler] " + Txt.F("warn_cfg_save", e.Message)); }
        }

        public static List<Item> Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var d = JsonUtility.FromJson<Data>(File.ReadAllText(FilePath, Encoding.UTF8));
                    if (d != null && d.items != null) return d.items;
                }
            }
            catch (Exception) { }
            return new List<Item>();
        }
    }

    // ================================================================== 更新版かどうかの判定
    /// <summary>
    /// .unitypackage には版の情報がないので、中身で判定する。まとめパッケージと違うファイルが、知っている「前の版」の中身と
    /// 同じなら更新版、「もっと新しい版」の中身と同じならプロジェクトの方が新しい。どちらでもなければ決めつけない。
    /// </summary>
    internal static class UpdateJudge
    {
        public enum Kind { NotInstalled, UpToDate, Update, ProjectNewer, Unknown }

        public class Known
        {
            public string path;
            public int relation;                 // 1: まとめパッケージの方が新しい / -1: こちらの方が新しい / 0: 分からない
            public Dictionary<Guid, ulong> map;
        }

        public class Verdict
        {
            public Kind kind;
            public string from;                  // 入っていた版（分かったとき）
            public bool vcc;                     // VCC で入れてある（Packages/）
            public int modified;                 // どの版とも違うファイル（ユーザーやツールが書き換えたもの）
        }

        /// <param name="sameRow">一覧の同じ行に前に入っていたもの（ユーザーが差し替えたもの）か</param>
        /// <param name="exported">どちらかがプロジェクトから書き出したもの（日時が版の新しさを表さない）か</param>
        public static int Relation(string current, long currentTicks, string other, long otherTicks, bool sameRow, bool exported)
        {
            bool a = VersionUtil.HasNumber(current), b = VersionUtil.HasNumber(other);
            if (a && b) return VersionUtil.IsNewer(current, other) ? 1 : VersionUtil.IsNewer(other, current) ? -1 : 0;
            if (a) return sameRow ? 1 : 0;       // 番号のない名前から番号付きに差し替えた
            if (b || exported) return 0;
            return currentTicks.CompareTo(otherTicks);
        }

        // Unity やユーザーがインポート後に書き換えることが多い種類
        static readonly HashSet<string> Editable = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { ".mat", ".prefab", ".asset", ".anim", ".controller", ".overridecontroller", ".unity", ".mask", ".playable", ".preset", ".json" };
        public static bool IsEditable(string path) { return Editable.Contains(Path.GetExtension(path)); }

        /// <param name="bundle">このパッケージから入るファイル（ほかのパッケージの中身が優先されるものは除く）</param>
        /// <param name="project">プロジェクトに入っているファイルの中身</param>
        /// <param name="editable">そのうち、あとから書き換えられやすい種類のもの</param>
        /// <param name="importedSame">このツールで、まったく同じ版をこのプロジェクトに入れたことがあるか</param>
        public static Verdict Judge(Dictionary<Guid, ulong> bundle, Dictionary<Guid, ulong> project, HashSet<Guid> editable,
            List<Known> known, bool importedSame)
        {
            var same = new List<Guid>(); var diff = new List<Guid>(); var missing = new List<Guid>();
            foreach (var kv in bundle)
            {
                ulong h;
                if (!project.TryGetValue(kv.Key, out h)) missing.Add(kv.Key);
                else if (h == kv.Value) same.Add(kv.Key);
                else diff.Add(kv.Key);
            }
            if (diff.Count == 0 && missing.Count == 0) return new Verdict { kind = Kind.UpToDate };

            var olders = known.Where(k => k.relation > 0).ToList();
            var newers = known.Where(k => k.relation < 0).ToList();
            int older = 0, newer = 0, modified = 0;
            foreach (var g in diff)
            {
                bool o = olders.Any(k => Match(k, g, project[g])), n = newers.Any(k => Match(k, g, project[g]));
                if (o && !n) older++;
                else if (n && !o) newer++;
                else if (!o) modified++;
            }
            // 一番よく合う前の版（表示用）
            var best = olders.Select(k => new { k, hit = project.Count(p => Match(k, p.Key, p.Value)), miss = project.Count(p => k.map.ContainsKey(p.Key) && !Match(k, p.Key, p.Value)) })
                .OrderBy(x => x.miss).ThenByDescending(x => x.hit).Select(x => x.k).FirstOrDefault();

            if (newer > 0) return new Verdict { kind = older > 0 ? Kind.Unknown : Kind.ProjectNewer, modified = modified };
            if (older > 0) return new Verdict { kind = Kind.Update, from = best.path, modified = modified };

            // ファイルが増えただけの更新: 前の版の中身がそろっていて、足りないのは前の版にないファイル
            foreach (var k in olders)
            {
                bool added = missing.Any(g => !k.map.ContainsKey(g));
                bool fits = !missing.Any(g => k.map.ContainsKey(g)) && same.All(g => Match(k, g, bundle[g]));
                if (added && fits && same.Count > 0) return new Verdict { kind = Kind.Update, from = k.path, modified = modified };
            }
            if (importedSame || diff.Count == 0) return new Verdict { kind = Kind.UpToDate, modified = modified };
            // 新しい版にしかない中身がすでに入っていて、違うのは書き換えられやすい種類だけ → 手を加えただけ
            bool hasNew = olders.Count > 0 && same.Any(g => olders.All(k => !Match(k, g, bundle[g])));
            if (hasNew && diff.All(editable.Contains)) return new Verdict { kind = Kind.UpToDate, modified = modified };
            return new Verdict { kind = Kind.Unknown, modified = modified };
        }

        static bool Match(Known k, Guid g, ulong h)
        {
            ulong x;
            return k.map.TryGetValue(g, out x) && x == h;
        }
    }

    // ================================================================== 更新版があるかの確認
    /// <summary>プロジェクトに入っている版より、まとめパッケージの方が新しいものを探す（画面からも、起動時の確認からも使う）</summary>
    internal class UpdateCheck
    {
        public class Item
        {
            public BundlerSource src;
            public Dictionary<Guid, ulong> map;       // このパッケージから入るファイル
            public HashSet<Guid> own;                 // ほかのパッケージと重ならないファイル（入っているかの判断に使う）
            public List<UpdateJudge.Known> known = new List<UpdateJudge.Known>();
            public UpdateJudge.Verdict verdict;
            public bool on, failed;
        }

        // 進み具合（裏のスレッドから書き換える）
        public volatile string phase = "upd_ph_read";
        public long bytesDone, bytesTotal;
        public double phaseStart = OriginIndex.Now;
        string watch;

        void Phase(string key, long total)
        {
            phase = key;
            System.Threading.Interlocked.Exchange(ref bytesDone, 0);
            System.Threading.Interlocked.Exchange(ref bytesTotal, total);
            phaseStart = OriginIndex.Now;
        }

        void Step(long n) { System.Threading.Interlocked.Add(ref bytesDone, n); }

        /// <summary>メインのスレッドで呼ぶ（重いところは裏で動く）。途中でやめたら null</summary>
        public async System.Threading.Tasks.Task<List<Item>> Run(List<BundlerSource> sources, string watch, Func<bool> cancelled)
        {
            this.watch = watch;
            var list = sources.Select(s => new Item { src = s }).ToList();
            // 1. まとめパッケージに入っているものの中身を読む
            await System.Threading.Tasks.Task.Run(() => ReadSources(list));
            if (cancelled()) return null;

            // 2. プロジェクトでの場所を調べる（Unity の機能なので裏ではできない）
            var pathOf = new Dictionary<Guid, string>();
            foreach (var it in list) if (it.map != null) Locate(it.map.Keys, pathOf);

            // 3. プロジェクトのファイルと比べ、違うものは手元にあるほかの版も調べる
            var project = new Dictionary<Guid, ulong>();
            await System.Threading.Tasks.Task.Run(() =>
            {
                HashProject(pathOf, project);
                ReadVersions(list, project);
            });
            if (cancelled()) return null;

            var editable = new HashSet<Guid>(pathOf.Where(kv => UpdateJudge.IsEditable(kv.Value)).Select(kv => kv.Key));
            var log = ImportLog.Load();
            foreach (var it in list.Where(x => x.map != null))
            {
                foreach (var k in it.known) Locate(k.map.Keys, pathOf);
                it.verdict = JudgeOne(it, list, project, pathOf, editable, log);
                it.on = it.verdict.kind == UpdateJudge.Kind.Update;
            }
            return list;
        }

        static void Locate(IEnumerable<Guid> guids, Dictionary<Guid, string> pathOf)
        {
            foreach (var g in guids)
            {
                if (pathOf.ContainsKey(g)) continue;
                var p = AssetDatabase.GUIDToAssetPath(g.ToString("N"));
                pathOf[g] = !string.IsNullOrEmpty(p) && File.Exists(p) ? p : "";
            }
        }

        void ReadSources(List<Item> list)
        {
            Phase("upd_ph_read", list.Sum(x => SizeOf(x.src.path)));
            foreach (var it in list)
            {
                try { it.map = OriginIndex.ToMap(OriginIndex.Get(it.src.path)); VersionStore.Remember(it.src.id, it.src.path); }
                catch (Exception) { it.failed = true; }
                Step(SizeOf(it.src.path));
            }
            // 同じファイルが複数のパッケージに入っていたら、上にある方の中身が使われる
            var taken = new HashSet<Guid>();
            var count = new Dictionary<Guid, int>();
            foreach (var it in list.Where(x => x.map != null))
                foreach (var g in it.map.Keys) { int c; count.TryGetValue(g, out c); count[g] = c + 1; }
            foreach (var it in list.Where(x => x.map != null))
            {
                it.own = new HashSet<Guid>(it.map.Keys.Where(g => count[g] == 1));
                it.map = it.map.Where(kv => taken.Add(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value);
            }
        }

        static long SizeOf(string path)
        {
            try { return ZipUtil.ReadSize(path); } catch (Exception) { return 0; }
        }

        void HashProject(Dictionary<Guid, string> pathOf, Dictionary<Guid, ulong> project)
        {
            var files = pathOf.Where(kv => kv.Value.StartsWith("Assets/")).ToList();
            Phase("upd_ph_project", files.Sum(kv => SizeOf(kv.Value)));
            foreach (var kv in files)
            {
                try { project[kv.Key] = OriginIndex.HashFile(kv.Value); Step(SizeOf(kv.Value)); }
                catch (Exception) { }
            }
        }

        void ReadVersions(List<Item> list, Dictionary<Guid, ulong> project)
        {
            // 入っていて、中身が違うものだけ調べればよい
            var need = list.Where(it => it.map != null && it.map.Keys.Any(project.ContainsKey)
                && it.map.Any(kv => { ulong h; return !project.TryGetValue(kv.Key, out h) || h != kv.Value; })).ToList();
            if (need.Count == 0) return;

            Phase("upd_ph_find", 0);
            var todo = new List<KeyValuePair<Item, string>>();
            foreach (var it in need)
            {
                var src = it.src;
                var stem = VersionUtil.Stem(src.path);
                long ticks = ZipUtil.TimeOf(src.path).Ticks;
                foreach (var e in VersionStore.Find(src.id, stem))
                {
                    var map = OriginIndex.ToMap(new OriginIndex.Cand { guids = e.guids, hashes = e.hashes });
                    if (e.id != src.id && !SameProduct(it, map, list)) continue;
                    if (string.Equals(e.path, src.path, StringComparison.OrdinalIgnoreCase) && e.ticks == ticks) continue;
                    Add(it, e.path, ticks, e.ticks, e.id == src.id, map);
                }
                if (stem.Length < 2) continue;
                foreach (var f in UnityPackageBundler.NearbyPackages(src, watch).Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    try { if (VersionUtil.Stem(f) != stem) continue; } catch (Exception) { continue; }
                    if (!string.Equals(f, src.path, StringComparison.OrdinalIgnoreCase)) todo.Add(new KeyValuePair<Item, string>(it, f));
                }
            }
            Phase("upd_ph_versions", todo.Sum(x => SizeOf(x.Value)));
            foreach (var t in todo)
            {
                try
                {
                    var c = OriginIndex.Get(t.Value);
                    var map = OriginIndex.ToMap(c);
                    if (SameProduct(t.Key, map, list)) Add(t.Key, t.Value, ZipUtil.TimeOf(t.Key.src.path).Ticks, c.ticks, false, map);
                }
                catch (Exception) { /* 壊れたファイルなどは飛ばす */ }
                Step(SizeOf(t.Value));
            }
        }

        // 名前が似ているだけの別の商品が入っているのを、「前の版が入っている」と間違えない
        static bool SameProduct(Item it, Dictionary<Guid, ulong> map, List<Item> list)
        {
            var stem = VersionUtil.Stem(it.src.path);
            var shared = new HashSet<Guid>(list.Where(x => x.map != null && VersionUtil.Stem(x.src.path) != stem).SelectMany(x => x.map.Keys));
            return OriginIndex.SameProduct(it.map, map, shared);
        }

        static void Add(Item it, string path, long ticks, long otherTicks, bool sameRow, Dictionary<Guid, ulong> map)
        {
            bool exported = ZipUtil.IsProjectExport(it.src.path) || ZipUtil.IsProjectExport(path);
            it.known.Add(new UpdateJudge.Known
            {
                path = path, map = map,
                relation = UpdateJudge.Relation(it.src.path, ticks, path, otherTicks, sameRow, exported),
            });
        }

        static UpdateJudge.Verdict JudgeOne(Item it, List<Item> all, Dictionary<Guid, ulong> project, Dictionary<Guid, string> pathOf,
            HashSet<Guid> editable, List<ImportLog.Item> log)
        {
            var none = new UpdateJudge.Verdict { kind = UpdateJudge.Kind.NotInstalled };
            if (it.map.Count == 0) return none;
            // 入っているか: このパッケージだけのファイルが半分以上あるか（同梱のシェーダーなどが重なっているだけでは数えない）
            var others = new HashSet<Guid>(all.Where(x => x != it && x.own != null).SelectMany(x => x.own));
            var sets = new List<List<Guid>> { (it.own.Count > 0 ? it.own : new HashSet<Guid>(it.map.Keys)).ToList() };
            foreach (var k in it.known) sets.Add(k.map.Keys.Where(g => !others.Contains(g) && (it.own.Contains(g) || !it.map.ContainsKey(g))).ToList());
            // VCC で入れたもの（Packages/）は VCC に任せる
            if (sets[0].Count(g => pathOf[g].StartsWith("Packages/")) * 2 >= sets[0].Count) { none.vcc = true; return none; }

            var rec = log.FirstOrDefault(x => x.id == it.src.id);
            bool installed = sets.Any(s => s.Count > 0 && s.Count(g => pathOf[g].StartsWith("Assets/")) * 2 >= s.Count)
                || (rec != null && sets[0].Any(project.ContainsKey));
            if (!installed) return none;

            var fi = new FileInfo(it.src.path);
            bool same = rec != null && fi.Exists && rec.size == fi.Length && rec.ticks == fi.LastWriteTimeUtc.Ticks
                && string.Equals(rec.path, it.src.path, StringComparison.OrdinalIgnoreCase);
            return UpdateJudge.Judge(it.map, project, editable, it.known, same);
        }
    }

    /// <summary>
    /// Unity を起動したときに 1 回だけ裏で確認して、更新版があるときだけポップアップを出す。
    /// ① ダウンロード済みで、まとめパッケージに入れていない更新版 → ② まとめパッケージの方がプロジェクトより新しいもの
    /// </summary>
    [InitializeOnLoad]
    internal static class UpdateNotice
    {
        const string DoneKey = "PackageBundler.StartupChecked";
        const string PrefOn = "PackageBundler.NotifyUpdates";
        static double readyAt = -1;

        public static bool Enabled
        {
            get { return EditorPrefs.GetBool(PrefOn, true); }
            set { EditorPrefs.SetBool(PrefOn, value); UnityPackageBundler.SyncNotify(); }
        }

        static UpdateNotice()
        {
            if (!Application.isBatchMode && !SessionState.GetBool(DoneKey, false)) EditorApplication.update += Wait;
        }

        // 起動直後の読み込みが落ち着くまで待つ
        static void Wait()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) { readyAt = -1; return; }
            double now = EditorApplication.timeSinceStartup;
            if (readyAt < 0) readyAt = now + 5;
            if (now < readyAt) return;
            EditorApplication.update -= Wait;
            if (Enabled) Check(); else SessionState.SetBool(DoneKey, true);
        }

        // 途中で再コンパイルが入ったら、終わったことにならないので次に確認し直す
        static async void Check()
        {
            if (checking) return;
            checking = true;
            try
            {
                var cfg = BundlerConfigStore.Load();
                // 保存していない変更があるときは、作業の途中なので何も出さない
                if (UnityPackageBundler.IsSaved(cfg))
                {
                    var found = await System.Threading.Tasks.Task.Run(() => UnityPackageBundler.FindNewerDownloads(cfg));
                    if (found.Count > 0) BundleUpdateWindow.Open(found);
                    else await CheckProject();
                }
            }
            catch (Exception e) { Debug.LogWarning("[PackageBundler] " + Txt.F("upd_error", e.Message)); }
            finally { checking = false; }
            SessionState.SetBool(DoneKey, true);
        }

        static bool checking;

        /// <summary>メニューからツールを開いたとき。閉じたあとや、起動時の確認がオフのときも、ここから確認できる</summary>
        public static void CheckAgain()
        {
            // 起動時の確認がまだなら、そちらに任せる
            if (!SessionState.GetBool(DoneKey, false) || BundleJob.Running) return;
            if (Resources.FindObjectsOfTypeAll<BundleUpdateWindow>().Length > 0 || Resources.FindObjectsOfTypeAll<UpdateImportWindow>().Length > 0) return;
            Check();
        }

        /// <summary>① でまとめパッケージを更新したあと。入れるものがなくても、終わったことが分かるように ② を出す</summary>
        public static async System.Threading.Tasks.Task AfterUpdate()
        {
            try
            {
                var cfg = BundlerConfigStore.Load();
                string preset;
                var sources = UnityPackageBundler.PresetSources(cfg, out preset);
                UpdateImportWindow.Open(sources, preset, cfg.watchFolder, await new UpdateCheck().Run(sources, cfg.watchFolder, () => false));
            }
            catch (Exception e) { Debug.LogWarning("[PackageBundler] " + Txt.F("upd_error", e.Message)); }
        }

        static async System.Threading.Tasks.Task CheckProject()
        {
            var cfg = BundlerConfigStore.Load();
            if (!UnityPackageBundler.IsSaved(cfg)) return;
            string preset;
            var sources = UnityPackageBundler.PresetSources(cfg, out preset);
            var list = await new UpdateCheck().Run(sources, cfg.watchFolder, () => false);
            if (HasUpdate(list)) UpdateImportWindow.Open(sources, preset, cfg.watchFolder, list);
        }

        public static bool HasUpdate(List<UpdateCheck.Item> items)
        {
            return items.Any(x => x.verdict != null && x.verdict.kind == UpdateJudge.Kind.Update);
        }
    }

    // ================================================================== 更新版のお知らせ ①: まとめパッケージに入れる
    internal class BundleUpdateWindow : EditorWindow
    {
        [Serializable]
        public class Found
        {
            public string id, from, to;   // 一覧の行、今のファイル、見つかった更新版（zip の中なら「zip::中のパス」）
            public bool on = true;
        }

        [SerializeField] List<Found> found;
        Button yes;
        VisualElement listBox, startup, bar;
        [NonSerialized] bool saving;   // 読み込み直すと裏の処理は消えるので、引き継がない

        public static void Open(List<Found> found)
        {
            foreach (var old in Resources.FindObjectsOfTypeAll<BundleUpdateWindow>()) old.Close();
            var w = CreateInstance<BundleUpdateWindow>();
            w.titleContent = new GUIContent(Txt.Tr("title"));
            w.found = found;
            NoticeUi.Show(w, found.Count);
        }

        void OnFocus() { JaFont.Check(); }

        void CreateGUI()
        {
            if (found == null || found.Count == 0) { EditorApplication.delayCall += () => { if (this != null) Close(); }; return; }
            var root = rootVisualElement;
            NoticeUi.Setup(root, "bup_msg");
            listBox = NoticeUi.Scroll(root);
            var card = NoticeUi.Card(listBox, "bup_sec");
            foreach (var x in found)
            {
                var f = x;
                NoticeUi.CheckRow(card, f.from, f.to, (ZipUtil.IsRef(f.to) ? ZipUtil.ZipOf(f.to) : f.to).Replace('\\', '/'), "", f.on, v => { f.on = v; UpdateButton(); });
            }
            var footer = NoticeUi.Footer(root);
            startup = NoticeUi.StartupToggle(footer);
            yes = NoticeUi.MainButton(footer, Yes);
            bar = NoticeUi.Bar(footer);
            NoticeUi.AddBarText(bar, new Label(Txt.Tr("job_save")));
            UpdateButton();
            NoticeUi.Fit(this);
        }

        void UpdateButton()
        {
            int n = found.Count(x => x.on);
            yes.text = Txt.F("bup_yes", n);
            yes.SetEnabled(n > 0);
            yes.style.display = saving ? DisplayStyle.None : DisplayStyle.Flex;
            bar.style.display = saving ? DisplayStyle.Flex : DisplayStyle.None;
            startup.style.display = saving ? DisplayStyle.None : DisplayStyle.Flex;
            listBox.SetEnabled(!saving);
        }

        void Update()
        {
            if (saving && bar != null && BundleJob.Running) bar[0].style.width = Length.Percent(BundleJob.Value * 100);
        }

        // 終わるまで閉じずに進み具合を出し、終わったら ② に切り替える（途中で閉じても保存は裏で続いて、終わったら ② が出る）。
        // 押さずに × で閉じたときは、② も出さない
        async void Yes()
        {
            var picked = found.Where(x => x.on).ToList();
            saving = true;
            UpdateButton();
            bool ok = await UnityPackageBundler.UpdateBundle(picked);
            if (ok)
            {
                if (this != null) bar[0].style.width = Length.Percent(100);
                await UpdateNotice.AfterUpdate();
                if (this != null) Close();
                return;
            }
            saving = false;
            if (this != null) UpdateButton();
        }
    }

    /// <summary>お知らせの 2 つの画面で使う部品</summary>
    internal static class NoticeUi
    {
        public static void Setup(VisualElement root, string msgKey)
        {
            var style = UnityPackageBundler.SharedStyle();
            if (style != null) root.styleSheets.Add(style);
            root.AddToClassList("pop-root");
            JaFont.Apply(root);
            // 起動時に急に出るので、どのツールのお知らせか分かるようにツール名を見出しにする
            var title = new Label(Txt.Tr("title"));
            title.AddToClassList("pop-title");
            root.Add(title);
            Note(root, Txt.Tr(msgKey)).AddToClassList("pop-upd-msg");
        }

        /// <summary>中身の数に合わせた高さで、Unity の画面の真ん中に出す</summary>
        public static void Show(EditorWindow w, int rows)
        {
            var size = new Vector2(420, Mathf.Clamp(260 + rows * 44, 340, 640));
            w.minSize = new Vector2(380, 240);
            w.ShowUtility();
            var main = EditorGUIUtility.GetMainWindowPosition();
            w.position = new Rect(main.center - size / 2, size);
        }

        /// <summary>中身がちょうど入る高さにする（文字の折り返しで変わるので、並べ終わってから測る）</summary>
        public static void Fit(EditorWindow w, int again = 2)
        {
            var root = w.rootVisualElement;
            root.schedule.Execute(() =>
            {
                var scroll = root.Q<ScrollView>();
                if (w == null || scroll == null || root.childCount == 0 || float.IsNaN(root.layout.height)) return;
                float hidden = Mathf.Max(0, scroll.contentContainer.layout.height - scroll.contentViewport.layout.height);
                float blank = root.layout.height - 12 - root.ElementAt(root.childCount - 1).layout.yMax;
                var p = w.position;
                // 端数の分だけ足りないと、動かないスクロールバーが出るので、切り上げて少し足す
                float h = Mathf.Clamp(Mathf.Ceil(p.height + hidden - blank + 2), 240, 680);
                if (Mathf.Abs(h - p.height) < 1) return;
                w.position = new Rect(p.x, p.y + (p.height - h) / 2, p.width, h);
                // スクロールバーが消えると文字の幅が変わるので、もう一度測る
                if (again > 0) Fit(w, again - 1);
            }).StartingIn(50);
        }

        public static VisualElement Scroll(VisualElement root)
        {
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("pop-scroll");
            root.Add(scroll);
            return scroll.contentContainer;
        }

        public static VisualElement Card(VisualElement parent, string titleKey)
        {
            var card = new VisualElement();
            card.AddToClassList("pop-card");
            if (titleKey != null)
            {
                var t = new Label(Txt.Tr(titleKey));
                t.AddToClassList("pop-card-title");
                card.Add(t);
            }
            parent.Add(card);
            return card;
        }

        public static Label Note(VisualElement parent, string text)
        {
            var l = new Label(text);
            l.AddToClassList("pop-upd-text");
            parent.Add(l);
            return l;
        }

        public static void CheckRow(VisualElement card, string from, string to, string tooltip, string note, bool on, Action<bool> onChange)
        {
            var row = new VisualElement();
            row.AddToClassList("pop-row");
            row.AddToClassList("pop-check-row");
            var t = new Toggle { value = on };
            row.Add(t);
            var col = new VisualElement();
            col.AddToClassList("pop-grow");
            string name, change;
            VersionUtil.Describe(from, to, out name, out change);
            var line = new VisualElement { tooltip = tooltip };
            line.AddToClassList("pop-upd-line");
            var label = new Label(name);
            label.AddToClassList("pop-upd-name");
            // 「Ver.1.0→」と「Ver.1.1」。新しい方だけ色を付ける
            int arrow = change.IndexOf('→') + 1;
            var ver = new VisualElement();
            ver.AddToClassList("pop-upd-ver");
            var current = new Label(arrow > 0 ? change.Substring(0, arrow) : change);
            current.AddToClassList("pop-upd-ver-text");
            ver.Add(current);
            if (arrow > 0)
            {
                var latest = new Label(change.Substring(arrow));
                latest.AddToClassList("pop-upd-ver-text");
                latest.AddToClassList("pop-upd-ver-text--new");
                ver.Add(latest);
            }
            // 版は途中で折り返さない。名前を並べるときなど、長いものだけは折り返す
            if (arrow == 1 || change.Length > 28) ver.AddToClassList("pop-upd-ver--long");
            line.Add(label);
            line.Add(ver);
            col.Add(line);
            if (note.Length > 0) Note(col, note);
            col.RegisterCallback<ClickEvent>(e => t.value = !t.value);
            row.Add(col);
            row.EnableInClassList("pop-check-row--off", !on);
            t.RegisterValueChangedCallback(e =>
            {
                row.EnableInClassList("pop-check-row--off", !e.newValue);
                onChange(e.newValue);
            });
            card.Add(row);
        }

        public static VisualElement Footer(VisualElement root)
        {
            var footer = new VisualElement();
            footer.AddToClassList("pop-footer");
            root.Add(footer);
            return footer;
        }

        public const string StartupName = "pop-startup";

        /// <summary>起動時の確認のオン・オフ（「まとめる」タブの設定と同じもの）</summary>
        public static VisualElement StartupToggle(VisualElement footer)
        {
            var row = new VisualElement();
            row.AddToClassList("pop-row");
            row.AddToClassList("pop-toggle-row");
            var t = new Toggle { value = UpdateNotice.Enabled, name = StartupName };
            t.RegisterValueChangedCallback(e => UpdateNotice.Enabled = e.newValue);
            var label = new Label(Txt.Tr("toggle_notify"));
            label.AddToClassList("pop-toggle-label");
            label.RegisterCallback<ClickEvent>(e => t.value = !t.value);
            row.Add(t);
            row.Add(label);
            footer.Add(row);
            return row;
        }

        public static Button MainButton(VisualElement footer, Action onClick)
        {
            var b = new Button(onClick);
            b.AddToClassList("pop-btn");
            footer.Add(b);
            return b;
        }

        /// <summary>ボタンの場所に出す進み具合のバー。bar[0] の幅を変えて進める</summary>
        public static VisualElement Bar(VisualElement parent)
        {
            var bar = new VisualElement();
            bar.AddToClassList("pop-job-bar");
            bar.style.display = DisplayStyle.None;
            var fill = new VisualElement();
            fill.AddToClassList("pop-job-fill");
            bar.Add(fill);
            parent.Add(bar);
            return bar;
        }

        public static void AddBarText(VisualElement bar, Label text)
        {
            text.AddToClassList("pop-job-text");
            bar.Add(text);
        }

        public static Button Link(VisualElement footer, Action onClick)
        {
            var b = new Button(onClick);
            b.AddToClassList("pop-link");
            b.AddToClassList("pop-link--center");
            footer.Add(b);
            return b;
        }
    }

    // ================================================================== 更新版のお知らせ ②: プロジェクトに入れる
    internal class UpdateImportWindow : EditorWindow
    {
        List<BundlerSource> sources;
        string presetName, watch;
        List<UpdateCheck.Item> items = new List<UpdateCheck.Item>();
        UpdateCheck check;
        bool checking;
        int run;
        string error;

        VisualElement busyBox, fill, listBox;
        Label message, busyTitle, busyEta;
        VisualElement startupRow;
        Button importButton, closeButton;

        /// <param name="presetSources">選択中のプリセットで入れるもの（一覧の順 = 上が優先）</param>
        /// <param name="found">起動時の確認で見つかったもの。なければ、開いてから確認する（① のあと）</param>
        public static void Open(List<BundlerSource> presetSources, string presetName, string watch, List<UpdateCheck.Item> found = null)
        {
            foreach (var old in Resources.FindObjectsOfTypeAll<UpdateImportWindow>()) old.Close();
            var w = CreateInstance<UpdateImportWindow>();
            w.titleContent = new GUIContent(Txt.Tr("title"));
            w.sources = presetSources;
            w.presetName = presetName;
            w.watch = watch;
            if (found != null) w.items = found;
            NoticeUi.Show(w, found != null ? found.Count(x => x.verdict != null && (x.verdict.kind == UpdateJudge.Kind.Update || x.verdict.kind == UpdateJudge.Kind.Unknown)) : 0);
        }

        void OnEnable() { EditorApplication.update += Tick; }
        void OnDisable() { EditorApplication.update -= Tick; run++; }
        void OnFocus() { JaFont.Check(); }

        void CreateGUI()
        {
            // スクリプトの再コンパイルで中身が消えたら閉じる（開き直せば確認し直せる）
            if (sources == null) { EditorApplication.delayCall += () => { if (this != null) Close(); }; return; }
            var root = rootVisualElement;
            NoticeUi.Setup(root, "upd_msg");
            message = root.Q<Label>(null, "pop-upd-msg");
            var preset = new Label(Txt.F("upd_preset", presetName));
            preset.AddToClassList("pop-count");
            root.Add(preset);

            busyBox = new VisualElement();
            busyBox.AddToClassList("pop-upd-busy");
            busyTitle = new Label();
            busyTitle.AddToClassList("pop-scan-title");
            var track = new VisualElement();
            track.AddToClassList("pop-scan-track");
            fill = new VisualElement();
            fill.AddToClassList("pop-scan-fill");
            track.Add(fill);
            busyEta = new Label();
            busyEta.AddToClassList("pop-scan-note");
            busyBox.Add(busyTitle);
            busyBox.Add(track);
            busyBox.Add(busyEta);
            root.Add(busyBox);

            listBox = NoticeUi.Scroll(root);
            var footer = NoticeUi.Footer(root);
            startupRow = NoticeUi.StartupToggle(footer);
            importButton = NoticeUi.MainButton(footer, Import);
            closeButton = NoticeUi.Link(footer, Close);
            closeButton.text = Txt.Tr("upd_close");

            if (items.Count > 0) Draw(); else StartCheck();
        }

        // -------------------------------------------------------------- 確認
        async void StartCheck()
        {
            int my = ++run;
            checking = true; error = null;
            check = new UpdateCheck();
            Draw();
            try
            {
                var list = await check.Run(sources, watch, () => my != run);
                if (list == null) return;
                items = list;
            }
            catch (Exception e)
            {
                if (my != run) return;
                error = e.Message;
                Debug.LogException(e);
            }
            checking = false;
            Draw();
        }

        // -------------------------------------------------------------- 表示
        void Tick()
        {
            if (!checking || check == null || busyBox == null) return;
            long total = System.Threading.Interlocked.Read(ref check.bytesTotal), done = System.Threading.Interlocked.Read(ref check.bytesDone);
            busyTitle.text = Txt.Tr(check.phase);
            fill.style.width = Length.Percent(total > 0 ? Mathf.Clamp01((float)done / total) * 100f : 0f);
            double t = OriginIndex.Now - check.phaseStart;
            busyEta.text = total <= 0 ? "" : done <= 0 || t < 5 ? Txt.Tr("proj_eta_calc")
                : ProjectPickWindow.EtaText(t * (total - done) / done);
        }

        void Draw()
        {
            if (listBox == null) return;
            busyBox.style.display = checking ? DisplayStyle.Flex : DisplayStyle.None;
            listBox.Clear();
            if (!checking)
            {
                var updates = items.Where(x => x.verdict != null && x.verdict.kind == UpdateJudge.Kind.Update).ToList();
                var unknown = items.Where(x => x.verdict != null && x.verdict.kind == UpdateJudge.Kind.Unknown).ToList();
                var failed = items.Where(x => x.failed).ToList();

                if (error != null) Note(Card(null), Txt.F("upd_error", error));
                else if (updates.Count == 0) Note(Card(null), Txt.Tr("upd_none"));
                else
                {
                    var card = Card("upd_sec");
                    foreach (var it in updates) Row(card, it);
                }
                if (unknown.Count > 0)
                {
                    var card = Card("upd_unknown_sec");
                    Note(card, Txt.Tr("upd_unknown_msg"));
                    foreach (var it in unknown) Row(card, it);
                }
                if (failed.Count > 0)
                    Note(Card(null), Txt.F("upd_failed", string.Join("\n", failed.Select(x => ShortName(x.src.path)))));
            }
            UpdateButton();
            NoticeUi.Fit(this);
        }

        VisualElement Card(string titleKey) { return NoticeUi.Card(listBox, titleKey); }

        static void Note(VisualElement parent, string text) { NoticeUi.Note(parent, text); }

        void Row(VisualElement card, UpdateCheck.Item it)
        {
            bool update = it.verdict.kind == UpdateJudge.Kind.Update;
            NoticeUi.CheckRow(card, update ? it.verdict.from : null, it.src.path, it.src.path.Replace('\\', '/'),
                it.verdict.modified > 0 && (update || it.verdict.kind == UpdateJudge.Kind.Unknown)
                    ? Txt.F(update ? "upd_modified" : "upd_differs", it.verdict.modified) : "", it.on, v => { it.on = v; UpdateButton(); });
        }

        static string ShortName(string path) { return VersionUtil.Label(path); }

        void UpdateButton()
        {
            int n = checking ? 0 : items.Count(x => x.on);
            importButton.text = checking ? Txt.Tr("upd_btn_wait") : Txt.F("upd_btn", n);
            importButton.SetEnabled(n > 0);
            // 入れるものがないときは「閉じる」だけにする
            bool any = !checking && items.Any(x => x.verdict != null && (x.verdict.kind == UpdateJudge.Kind.Update || x.verdict.kind == UpdateJudge.Kind.Unknown));
            bool updates = !checking && UpdateNotice.HasUpdate(items);
            importButton.style.display = checking || any ? DisplayStyle.Flex : DisplayStyle.None;
            startupRow.style.display = updates ? DisplayStyle.Flex : DisplayStyle.None;
            message.style.display = checking || updates ? DisplayStyle.Flex : DisplayStyle.None;
            message.text = Txt.Tr(checking ? "upd_wait" : "upd_msg");
            closeButton.style.display = checking || any ? DisplayStyle.None : DisplayStyle.Flex;
        }

        // -------------------------------------------------------------- インポート
        void Import()
        {
            var picked = items.Where(x => x.on).Select(x => x.src).ToList();
            if (picked.Count == 0) return;
            if (PartialImport.Run(sources, picked)) Close();
        }
    }

    /// <summary>まとめパッケージの一部だけをプロジェクトにインポートする</summary>
    internal static class PartialImport
    {
        /// <param name="sources">まとめパッケージに入れるもの（一覧の順 = 上が優先）。picked はこの中から選ぶ</param>
        public static bool Run(List<BundlerSource> sources, List<BundlerSource> picked)
        {
            // 重なったファイルでどれを優先するかを決めるため、選んでいないものも渡す（書き出すのは選んだものだけ）
            var order = sources.Where(s => File.Exists(s.path)).Reverse().ToList();
            var gone = picked.Where(s => !File.Exists(s.path)).ToList();
            if (gone.Count > 0)
            {
                EditorUtility.DisplayDialog(Txt.Tr("dlg_title"),
                    Txt.F("dlg_missing", string.Join("\n", gone.Select(s => Path.GetFileName(s.path)))), Txt.Tr("dlg_ok"));
                return false;
            }
            var tmp = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/PackageBundler_Updates.unitypackage"));
            try
            {
                EditorUtility.DisplayProgressBar(Txt.Tr("dlg_title"), Txt.Tr("upd_ph_read"), 0);
                var plan = Plan(order.Select(s => s.path).ToList(), new HashSet<int>(picked.Select(s => order.IndexOf(s))),
                    g => { var p = AssetDatabase.GUIDToAssetPath(g); return !string.IsNullOrEmpty(p) && (File.Exists(p) || Directory.Exists(p)); });
                // 1 個だけで、ほかのパッケージの中身が優先されるファイルもなければ、作り直さずそのまま入れる（普通のインポートと同じ速さ）
                // Unity が読めない形のものは、作り直してから入れる（そのまま渡すと、何も言わずに何もしない）
                if (plan.asIs != null && Bundler.UnityCanRead(plan.asIs)) tmp = plan.asIs;
                else Debug.Log("[PackageBundler]\n" + Bundler.Build(plan.sources, tmp, null,
                    (msg, p) => EditorUtility.DisplayProgressBar(Txt.Tr("dlg_title"), msg, p), plan.only, plan.skip, true));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorUtility.ClearProgressBar();
                EditorUtility.DisplayDialog(Txt.Tr("dlg_title"), Txt.F("dlg_build_fail", e.Message), Txt.Tr("dlg_ok"));
                return false;
            }
            finally { EditorUtility.ClearProgressBar(); }
            ImportLog.Begin(tmp, picked);
            AssetDatabase.ImportPackage(tmp, UnityPackageBundler.InteractiveImport);
            return true;
        }

        public class PlanResult
        {
            public string asIs;                 // このファイルをそのまま入れればよい
            public List<string> sources;        // 読む必要があるパッケージだけ（後ろのものほど優先）
            public HashSet<int> only;           // そのうち、選んだもの
            public HashSet<string> skip = new HashSet<string>();
        }

        /// <summary>
        /// まとめパッケージ全部を読み直さずに済むよう、覚えてある中身の一覧から、読むパッケージを決める。
        /// 選んでいない方が優先されるファイルは、プロジェクトにもうあるなら入れない（古い中身で上書きしないため）。
        /// </summary>
        /// <param name="order">まとめパッケージに入れるもの（後ろのものほど優先）</param>
        public static PlanResult Plan(List<string> order, HashSet<int> picked, Func<string, bool> exists)
        {
            var r = new PlanResult();
            var guids = new Guid[order.Count][];
            for (int i = 0; i < order.Count; i++)
            {
                try { guids[i] = OriginIndex.Get(order[i]).guids; }
                catch (Exception e)
                {
                    if (picked.Contains(i)) throw new IOException(Path.GetFileName(order[i]) + "\n" + e.Message, e);
                    // 選んでいないものが壊れていても、選んだものは入れられる
                    guids[i] = new Guid[0];
                    Debug.LogWarning("[PackageBundler] " + Path.GetFileName(order[i]) + ": " + e.Message);
                }
            }
            var wanted = new HashSet<Guid>(picked.SelectMany(i => guids[i]));
            var winner = new Dictionary<Guid, int>();
            for (int i = 0; i < order.Count; i++)
                foreach (var g in guids[i])
                    if (wanted.Contains(g)) winner[g] = i;
            var use = new HashSet<int>(picked);
            foreach (var kv in winner.Where(x => !picked.Contains(x.Value)))
            {
                var g = kv.Key.ToString("N");
                if (exists(g)) r.skip.Add(g); else use.Add(kv.Value);
            }
            var idx = use.OrderBy(x => x).ToList();
            r.sources = idx.Select(x => order[x]).ToList();
            r.only = new HashSet<int>(idx.Select((x, k) => picked.Contains(x) ? k : -1).Where(k => k >= 0));
            if (idx.Count == 1 && r.skip.Count == 0) r.asIs = r.sources[0];
            return r;
        }
    }

    // ================================================================== このツール自身の更新
    /// <summary>
    /// GitHub のリリースから最新版の番号だけを調べる（送るものはない。Unity を起動してから、画面を最初に開いたときに 1 回）。
    /// 新しい版の zip が「更新版を探す場所」にあれば、解凍しなくてもそのままインポートできる。
    /// </summary>
    internal static class SelfUpdate
    {
        const string LatestUrl = "https://api.github.com/repos/OrcaFox-TailandTide/package-bundler/releases/latest";
        const string BoothUrl = "https://tail-and-tide.booth.pm/items/9196401";
        const string Key = "PackageBundler.LatestVersion";
        static bool asking, searching;

        [Serializable] class Release { public string tag_name = ""; }

        /// <summary>今より新しい版の番号。ないとき・分からないときは null</summary>
        public static string Latest
        {
            get
            {
                var v = SessionState.GetString(Key, "");
                return IsNewer(v, UnityPackageBundler.Version) ? v : null;
            }
        }

        /// <summary>ダウンロード済みの新しい版（zip の中なら「zip::中のパス」）。なければ null</summary>
        public static string File { get; private set; }

        public static bool IsNewer(string a, string b)
        {
            System.Version x, y;
            return System.Version.TryParse(a, out x) && (!System.Version.TryParse(b, out y) || x > y);
        }

        public static void Check(Action done)
        {
            if (asking || SessionState.GetString(Key, "").Length > 0) return;
            asking = true;
            var req = UnityEngine.Networking.UnityWebRequest.Get(LatestUrl);
            req.timeout = 15;
            req.SendWebRequest().completed += _ =>
            {
                asking = false;
                string v = "-";   // つながらないときは何も出さず、この起動の間はもう調べない
                try
                {
                    if (req.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
                        v = JsonUtility.FromJson<Release>(req.downloadHandler.text).tag_name.TrimStart('v', 'V');
                }
                catch (Exception) { }
                req.Dispose();
                SessionState.SetString(Key, string.IsNullOrEmpty(v) ? "-" : v);
                done();
            };
        }

        /// <summary>ダウンロードした新しい版を裏で探す</summary>
        public static async void Search(string watch, Action done)
        {
            if (searching || Latest == null) return;
            searching = true;
            try
            {
                // 画面を選ぶたびに全部を見直さない（続けて呼ばれたら、15 秒たってから 1 回だけ探す）
                double wait = watch == searchedPlace ? 15 - (OriginIndex.Now - searchedAt) : 0;
                if (wait > 0) await System.Threading.Tasks.Task.Delay((int)(wait * 1000));
                var found = await System.Threading.Tasks.Task.Run(() => Find(watch, UnityPackageBundler.Version));
                if (found == File) return;
                File = found;
                done();
            }
            catch (Exception) { /* 見つけられなくても、BOOTH は開ける */ }
            finally { searching = false; searchedPlace = watch; searchedAt = OriginIndex.Now; }
        }
        static string searchedPlace;
        static double searchedAt;

        /// <summary>current より新しい版のうち、一番新しいもの</summary>
        public static string Find(string watch, string current)
        {
            var files = new List<string>();
            if (!string.IsNullOrEmpty(watch)) UnityPackageBundler.ListPackages(watch, 4, files);
            string best = null, bestVersion = current;
            foreach (var f in files)
            {
                var v = VersionOf(ZipUtil.IsRef(f) ? ZipUtil.EntryOf(f) : f) ?? (ZipUtil.IsRef(f) ? VersionOf(ZipUtil.ZipOf(f)) : null);
                if (v == null || !IsNewer(v, bestVersion) || !IsThisTool(f)) continue;
                best = f; bestVersion = v;
            }
            return best;
        }

        static string VersionOf(string path)
        {
            var m = Regex.Match(path.Replace('\\', '/'), @"(?:^|/)PackageBundler_v?(\d+\.\d+\.\d+)[^/]*$", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value : null;
        }

        // 名前が同じだけの別のファイルを入れないよう、中身も確かめる
        static bool IsThisTool(string f)
        {
            try { return OriginIndex.Get(f).guids.Contains(new Guid(UnityPackageBundler.ScriptGuid)); }
            catch (Exception) { return false; }
        }

        public static void OpenPage() { Application.OpenURL(BoothUrl); }

        public static void Import()
        {
            try
            {
                var path = ZipUtil.IsRef(File) ? ZipUtil.Extract(File) : File;
                AssetDatabase.ImportPackage(path, UnityPackageBundler.InteractiveImport);
            }
            catch (Exception e)
            {
                EditorUtility.DisplayDialog(Txt.Tr("dlg_title"), Txt.F("zip_fail", Path.GetFileName(ZipUtil.IsRef(File) ? ZipUtil.ZipOf(File) : File), e.Message), Txt.Tr("dlg_ok"));
            }
        }
    }

    // ================================================================== ウィンドウ
    public class UnityPackageBundler : EditorWindow
    {
        /// <summary>ツールのバージョン（配布パッケージのファイル名・README もここから作る）</summary>
        public const string Version = "1.0.1";
        internal const string ScriptGuid = "3f5e7a9c1b2d4e6f8a0c2e4f6b8d0a17";

        const string PrefTab = "PackageBundler.Tab";
        const string PrefInteractive = "PackageBundler.InteractiveImport";
        static string PrefPreset { get { return "PackageBundler.Preset." + Application.dataPath; } }

        BundlerConfig cfg;
        PopL10n l10n;
        readonly Dictionary<string, string> newer = new Dictionary<string, string>();
        bool interactiveImport = true;
        string selectedPresetId = ""; // "" = すべて（組み込み）
        int currentTab;
        [NonSerialized] bool renaming;
        [NonSerialized] int dragFrom = -1, dragTo = -1;

        // タブ
        Button[] tabButtons;
        VisualElement[] pages;
        VisualElement[] footers;

        // まとめる
        VisualElement sourcesBox;
        VisualElement selfBand;
        Label selfText;
        Button selfButton;
        ScrollView scroll;
        VisualElement saveBar, importBar;
        Label dropZone, badge, importCountLabel;
        VisualElement dropOverlay;
        Button buildButton, revealButton;

        // プリセット
        DropdownField presetDropdown;
        VisualElement presetChecks, nameRow, allRow;
        Label nameLabel, presetHint;
        TextField nameField;
        Button renameButton, deleteButton, importButton, allOnButton, allOffButton;

        // 設定
        Label outputPathLabel, watchPathLabel;
        Toggle selfToggle, interactiveToggle;

        [MenuItem("Tools/Package Bundler")]
        static void Open()
        {
            var w = GetWindow<UnityPackageBundler>("Package Bundler");
            w.minSize = new Vector2(400, 380);
            UpdateNotice.CheckAgain();
        }

        void OnEnable()
        {
            cfg = BundlerConfigStore.Load();
            interactiveImport = EditorPrefs.GetBool(PrefInteractive, true);
            selectedPresetId = EditorPrefs.GetString(PrefPreset, "");
            EditorApplication.update += PollScan;
        }

        void OnDisable()
        {
            EditorApplication.update -= PollScan;
        }

        void OnFocus()
        {
            JaFont.Check();
            // 別の Unity で一覧を変えた場合にも追従する（入力中の名前はそのまま残る）
            cfg = BundlerConfigStore.Load();
            if (sourcesBox != null) RefreshAll();
        }

        // ほかの方法で入れたり消したりしたときも、「インポート」を出すかどうかを確かめ直す
        void OnProjectChange()
        {
            if (cfg == null || !cfg.sources.Any(x => x.fresh)) return;
            recheck.UnionWith(notInstalled.Keys);   // 確かめ終わるまでは、今の表示のままにする
            if (sourcesBox != null && dragFrom < 0) DrawSources();
        }

        void Save() { BundlerConfigStore.Save(cfg); }

        /// <summary>VCC（VPM パッケージ）として Packages/ に入っているか</summary>
        static bool InstalledAsPackage { get { return ScriptPath().StartsWith("Packages/"); } }

        /// <summary>このスクリプトの場所。GUID は .unitypackage 版も VCC 版も同じ</summary>
        static string ScriptPath() { return AssetDatabase.GUIDToAssetPath(ScriptGuid) ?? ""; }

        ImportPreset SelectedPreset
        {
            get { return string.IsNullOrEmpty(selectedPresetId) ? null : cfg.presets.FirstOrDefault(p => p.id == selectedPresetId); }
        }

        void SelectPreset(string id)
        {
            selectedPresetId = id ?? "";
            EditorPrefs.SetString(PrefPreset, selectedPresetId);
        }

        // -------------------------------------------------------------- 画面づくり
        void CreateGUI()
        {
            if (cfg == null) cfg = BundlerConfigStore.Load();
            l10n = new PopL10n(Txt.T);

            var root = rootVisualElement;
            var style = LoadStyle();
            if (style != null) root.styleSheets.Add(style);
            root.AddToClassList("pop-root");
            JaFont.Apply(root);

            // ヘッダー
            var header = new VisualElement();
            header.AddToClassList("pop-header");
            var titleCol = new VisualElement();
            titleCol.AddToClassList("pop-title-col");
            var titleRow = Row();
            var title = l10n.Text(new Label(), "title");
            title.AddToClassList("pop-title");
            titleRow.Add(title);
            var ver = new Label("v" + Version);
            ver.AddToClassList("pop-version");
            titleRow.Add(ver);
            var subtitle = l10n.Text(new Label(), "subtitle");
            subtitle.AddToClassList("pop-subtitle");
            titleCol.Add(titleRow);
            titleCol.Add(subtitle);
            header.Add(titleCol);
            header.Add(BuildLangSwitch());
            root.Add(header);

            // このツール自身の新しい版があるときだけ出る帯
            selfBand = new VisualElement();
            selfBand.AddToClassList("pop-self-band");
            selfText = new Label();
            selfText.AddToClassList("pop-self-text");
            selfBand.Add(selfText);
            selfButton = new Button(() => { if (SelfUpdate.File != null) SelfUpdate.Import(); else SelfUpdate.OpenPage(); });
            selfButton.AddToClassList("pop-btn-sm");
            selfButton.AddToClassList("pop-btn-sm--main");
            selfBand.Add(selfButton);
            root.Add(selfBand);

            // タブ
            var bar = new VisualElement();
            bar.AddToClassList("pop-tabs");
            string[] tabKeys = { "tab_build", "tab_import" };
            string[] tipKeys = { "tip_tab_build", "tip_tab_import" };
            tabButtons = new Button[tabKeys.Length];
            for (int i = 0; i < tabKeys.Length; i++)
            {
                int idx = i;
                var b = l10n.Tip(l10n.Text(new Button(() => SelectTab(idx)), tabKeys[i]), tipKeys[i]);
                b.AddToClassList("pop-tab");
                bar.Add(b);
                tabButtons[i] = b;
            }
            root.Add(bar);

            scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("pop-scroll");
            root.Add(scroll);

            pages = new[] { BuildPageBundle(), BuildPagePresets() };
            foreach (var p in pages) scroll.Add(p);

            footers = new[] { BuildFooterBundle(), BuildFooterPresets() };
            foreach (var f in footers) root.Add(f);

            // 一番下: 前回の結果（開閉できる）

            // ウィンドウのどこにドロップしても追加できる。ドラッグ中は全体を半透明で覆う
            dropOverlay = new VisualElement();
            dropOverlay.AddToClassList("pop-drop-overlay");
            dropOverlay.pickingMode = PickingMode.Ignore;
            var dropPill = l10n.Text(new Label(), "drop_overlay");
            dropPill.AddToClassList("pop-drop-overlay-pill");
            dropPill.pickingMode = PickingMode.Ignore;
            dropOverlay.Add(dropPill);
            dropOverlay.style.display = DisplayStyle.None;
            root.Add(dropOverlay);
            RegisterDrop(root);

            SelectTab(Mathf.Clamp(EditorPrefs.GetInt(PrefTab, 0), 0, 1));
            RefreshAll();
        }

        void SelectTab(int i)
        {
            if (i != currentTab) HideNameRow();
            currentTab = i;
            EditorPrefs.SetInt(PrefTab, i);
            for (int j = 0; j < pages.Length; j++)
            {
                pages[j].style.display = j == i ? DisplayStyle.Flex : DisplayStyle.None;
                footers[j].style.display = j == i ? DisplayStyle.Flex : DisplayStyle.None;
                tabButtons[j].EnableInClassList("pop-tab--active", j == i);
            }
        }

        // ---- まとめる
        VisualElement BuildPageBundle()
        {
            var page = new VisualElement();
            var card = NewCard(page);
            var titleRow = Row();
            titleRow.AddToClassList("pop-card-title-row");
            var title = l10n.Text(new Label(), "sec_packages");
            title.AddToClassList("pop-card-title");
            titleRow.Add(title);
            card.Add(titleRow);

            // 追加する場所は一覧の上（一覧が長くてもスクロールしなくて済む）
            dropZone = l10n.Tip(new Label(), "tip_drop");
            dropZone.AddToClassList("pop-drop");
            dropZone.RegisterCallback<ClickEvent>(e =>
            {
                var p = PickPackage(null);
                if (p != null) AddFile(p);
            });
            card.Add(dropZone);

            // 今のプロジェクトに入っているツールなどをパッケージにして登録する
            // リンクと注釈をまとめて 1 つのボタンにする（注釈のところを押しても開く）
            var fromProjectRow = l10n.Tip(new Button(() => ProjectPickWindow.Show(cfg.watchFolder, OriginCandidates(), AddFromProject)), "tip_from_project");
            fromProjectRow.AddToClassList("pop-note-row");
            var fromProject = l10n.Text(new Label(), "btn_from_project");
            fromProject.AddToClassList("pop-note-link");
            fromProject.pickingMode = PickingMode.Ignore;
            var fromProjectNote = l10n.Text(new Label(), "note_from_project");
            fromProjectNote.AddToClassList("pop-note");
            fromProjectNote.pickingMode = PickingMode.Ignore;
            fromProjectRow.Add(fromProject);
            fromProjectRow.Add(fromProjectNote);
            card.Add(fromProjectRow);

            sourcesBox = new VisualElement();
            sourcesBox.AddToClassList("pop-list");
            card.Add(sourcesBox);

            // 更新版を探している間の幕（操作は止めない）
            scanOverlay = new VisualElement();
            scanOverlay.AddToClassList("pop-scan-overlay");
            scanOverlay.pickingMode = PickingMode.Ignore;
            var scanBox = new VisualElement();
            scanBox.AddToClassList("pop-scan-box");
            scanBox.pickingMode = PickingMode.Ignore;
            var scanTitle = l10n.Text(new Label(), "scan_overlay");
            scanTitle.AddToClassList("pop-scan-title");
            scanTitle.pickingMode = PickingMode.Ignore;
            var scanTrack = new VisualElement();
            scanTrack.AddToClassList("pop-scan-track");
            scanTrack.pickingMode = PickingMode.Ignore;
            scanFill = new VisualElement();
            scanFill.AddToClassList("pop-scan-fill");
            scanFill.pickingMode = PickingMode.Ignore;
            scanTrack.Add(scanFill);
            scanPercent = new Label();
            scanPercent.AddToClassList("pop-scan-percent");
            scanPercent.pickingMode = PickingMode.Ignore;
            var scanNote = l10n.Text(new Label(), "scan_note");
            scanNote.AddToClassList("pop-scan-note");
            scanNote.pickingMode = PickingMode.Ignore;
            scanBox.Add(scanTitle);
            scanBox.Add(scanTrack);
            scanBox.Add(scanPercent);
            scanBox.Add(scanNote);
            scanOverlay.Add(scanBox);
            scanOverlay.style.display = DisplayStyle.None;
            card.Add(scanOverlay);

            selfToggle = ToggleRow(card, "toggle_self", cfg.includeSelf, v => { cfg.includeSelf = v; Save(); RefreshAll(); });
            selfToggle.parent.AddToClassList("pop-option-row");
            // VCC で入れた場合はツール本体を VCC が管理するので、まとめに同梱しない
            if (InstalledAsPackage) selfToggle.parent.style.display = DisplayStyle.None;

            AddSettingsCard(page);
            return page;
        }

        VisualElement BuildFooterBundle()
        {
            var footer = new VisualElement();
            footer.AddToClassList("pop-footer");


            buildButton = new Button(async () => await DoBuild());
            buildButton.AddToClassList("pop-btn");
            footer.Add(buildButton);
            saveBar = NewBar(footer, "job_save");

            badge = l10n.Text(new Label(), "badge_done");
            badge.AddToClassList("pop-badge");
            badge.style.display = DisplayStyle.None;
            footer.Add(badge);

            var linkRow = Row();
            linkRow.AddToClassList("pop-link-row");
            revealButton = l10n.Text(new Button(() => EditorUtility.RevealInFinder(cfg.outputPath)), "btn_reveal");
            revealButton.AddToClassList("pop-link");
            linkRow.Add(revealButton);
            footer.Add(linkRow);
            return footer;
        }

        // ---- プリセット
        VisualElement BuildPagePresets()
        {
            var page = new VisualElement();
            var card = NewCard(page);
            var title = l10n.Text(new Label(), "sec_preset_make");
            title.AddToClassList("pop-card-title");
            card.Add(title);

            var pick = Row();
            var lbl = l10n.Text(new Label(), "lbl_preset");
            lbl.AddToClassList("pop-inline-label");
            pick.Add(lbl);
            presetDropdown = new DropdownField();
            presetDropdown.AddToClassList("pop-grow");
            presetDropdown.RegisterValueChangedCallback(e =>
            {
                int i = presetDropdown.index;
                SelectPreset(i <= 0 ? "" : cfg.presets[i - 1].id);
                HideNameRow();
                RefreshAll();
            });
            pick.Add(presetDropdown);
            var add = IconButton("＋", "tip_preset_add", () => ShowNameRow(false));
            add.AddToClassList("pop-icon-btn--sub");
            pick.Add(add);
            renameButton = SmallButton("btn_rename", () => ShowNameRow(true));
            pick.Add(renameButton);
            deleteButton = IconButton("×", "tip_preset_del", DeletePreset);
            deleteButton.AddToClassList("pop-icon-btn--danger");
            pick.Add(deleteButton);
            card.Add(pick);

            // 名前入力（新規・名前変更のときだけ出す）
            nameRow = new VisualElement();
            nameRow.AddToClassList("pop-name-box");
            nameLabel = new Label();
            nameLabel.AddToClassList("pop-field-label");
            nameRow.Add(nameLabel);
            var nr = Row();
            nameField = new TextField();
            nameField.AddToClassList("pop-grow");
            nameField.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) ConfirmName();
                else if (e.keyCode == KeyCode.Escape) HideNameRow();
            });
            nr.Add(nameField);
            var ok = SmallButton("btn_ok", ConfirmName);
            ok.AddToClassList("pop-btn-sm--main");
            nr.Add(ok);
            nr.Add(SmallButton("btn_cancel", HideNameRow));
            nameRow.Add(nr);
            nameRow.style.display = DisplayStyle.None;
            card.Add(nameRow);

            presetHint = new Label();
            presetHint.AddToClassList("pop-note");
            card.Add(presetHint);

            allRow = Row();
            allRow.AddToClassList("pop-all-row");
            allOnButton = SmallButton("btn_all_on", () => SetAll(true));
            allOffButton = SmallButton("btn_all_off", () => SetAll(false));
            allRow.Add(allOnButton);
            allRow.Add(allOffButton);
            card.Add(allRow);

            importCountLabel = new Label();
            importCountLabel.AddToClassList("pop-count");
            card.Add(importCountLabel);

            presetChecks = new VisualElement();
            presetChecks.AddToClassList("pop-list");
            card.Add(presetChecks);
            return page;
        }

        VisualElement BuildFooterPresets()
        {
            var footer = new VisualElement();
            footer.AddToClassList("pop-footer");
            interactiveToggle = ToggleRow(footer, "toggle_interactive", interactiveImport, v =>
            {
                interactiveImport = v;
                EditorPrefs.SetBool(PrefInteractive, v);
            });
            importButton = new Button(ImportToProject);
            importButton.AddToClassList("pop-btn");
            footer.Add(importButton);
            importBar = NewBar(footer, "job_import");
            return footer;
        }

        VisualElement NewBar(VisualElement parent, string key)
        {
            var bar = NoticeUi.Bar(parent);
            NoticeUi.AddBarText(bar, l10n.Text(new Label(), key));
            return bar;
        }

        // ---- 設定
        void AddSettingsCard(VisualElement page)
        {
            var card = NewCard(page);
            var title = l10n.Text(new Label(), "sec_settings");
            title.AddToClassList("pop-card-title");
            card.Add(title);
            outputPathLabel = PathRow(card, "lbl_output", () =>
            {
                var dir = string.IsNullOrEmpty(cfg.outputPath) ? "" : Path.GetDirectoryName(cfg.outputPath);
                var name = string.IsNullOrEmpty(cfg.outputPath) ? "MyStarterBundle" : Path.GetFileNameWithoutExtension(cfg.outputPath);
                var p = EditorUtility.SaveFilePanel(Txt.Tr("pick_output"), dir, name, "unitypackage");
                if (string.IsNullOrEmpty(p)) return;
                if (cfg.lastBuildOutput.Length == 0) cfg.lastBuildOutput = cfg.outputPath;   // v1.0.0 までの記録を引き継ぐ
                cfg.outputPath = Norm(p); Save(); RefreshAll();
            });
            watchPathLabel = PathRow(card, "lbl_watch", () =>
            {
                var p = EditorUtility.OpenFolderPanel(Txt.Tr("pick_watch"), cfg.watchFolder, "");
                if (!string.IsNullOrEmpty(p)) { cfg.watchFolder = Norm(p); Save(); RefreshAll(); }
            });
            notifyToggle = ToggleRow(card, "toggle_notify", UpdateNotice.Enabled, v => UpdateNotice.Enabled = v);
            notifyToggle.parent.AddToClassList("pop-option-row");

        }

        VisualElement BuildLangSwitch()
        {
            var box = new VisualElement();
            box.AddToClassList("pop-lang");
            var ja = new Button { text = "日本語" };
            var en = new Button { text = "EN" };
            ja.AddToClassList("pop-lang-btn");
            en.AddToClassList("pop-lang-btn");

            void Mark()
            {
                ja.EnableInClassList("pop-lang-btn--active", PopL10n.Current == PopLang.Ja);
                en.EnableInClassList("pop-lang-btn--active", PopL10n.Current == PopLang.En);
            }
            void Switch(PopLang lang)
            {
                PopL10n.Current = lang;
                Mark();
                l10n.Apply();
                RefreshAll();
            }
            ja.clicked += () => Switch(PopLang.Ja);
            en.clicked += () => Switch(PopLang.En);

            box.Add(ja);
            box.Add(en);
            Mark();
            return box;
        }

        /// <summary>この画面以外で使う PopTool.uss。GUID は .unitypackage 版も VCC 版も同じ</summary>
        internal static StyleSheet SharedStyle()
        {
            var path = AssetDatabase.GUIDToAssetPath("e4a6c8e0b2d44f6a8c0e2a4c6e8b0d52");
            return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<StyleSheet>(path);
        }

        StyleSheet LoadStyle()
        {
            var script = MonoScript.FromScriptableObject(this);
            var dir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(script));
            if (string.IsNullOrEmpty(dir)) return null;
            return AssetDatabase.LoadAssetAtPath<StyleSheet>(Path.Combine(dir, "PopTool.uss").Replace('\\', '/'));
        }

        // ---- 部品
        static VisualElement NewCard(VisualElement parent)
        {
            var card = new VisualElement();
            card.AddToClassList("pop-card");
            parent.Add(card);
            return card;
        }

        static VisualElement Row()
        {
            var r = new VisualElement();
            r.AddToClassList("pop-row");
            return r;
        }

        Button SmallButton(string key, Action onClick)
        {
            var b = l10n.Text(new Button(onClick), key);
            b.AddToClassList("pop-btn-sm");
            return b;
        }

        Button IconButton(string text, string tipKey, Action onClick)
        {
            var b = l10n.Tip(new Button(onClick) { text = text }, tipKey);
            b.AddToClassList("pop-icon-btn");
            return b;
        }

        Label PathRow(VisualElement parent, string labelKey, Action onChange)
        {
            var lbl = l10n.Text(new Label(), labelKey);
            lbl.AddToClassList("pop-field-label");
            parent.Add(lbl);
            var row = Row();
            var path = new Label();
            path.AddToClassList("pop-path");
            row.Add(path);
            row.Add(SmallButton("btn_change", onChange));
            parent.Add(row);
            return path;
        }

        Toggle notifyToggle;

        /// <summary>どこかでオン・オフを変えたとき、開いているほかの画面にも反映する</summary>
        internal static void SyncNotify()
        {
            foreach (var w in Resources.FindObjectsOfTypeAll<UnityPackageBundler>())
                if (w.notifyToggle != null) w.notifyToggle.SetValueWithoutNotify(UpdateNotice.Enabled);
            foreach (var w in Resources.FindObjectsOfTypeAll<BundleUpdateWindow>().Cast<EditorWindow>().Concat(Resources.FindObjectsOfTypeAll<UpdateImportWindow>()))
            {
                var t = w.rootVisualElement.Q<Toggle>(NoticeUi.StartupName);
                if (t != null) t.SetValueWithoutNotify(UpdateNotice.Enabled);
            }
        }

        Toggle ToggleRow(VisualElement parent, string key, bool value, Action<bool> onChange)
        {
            var row = Row();
            row.AddToClassList("pop-toggle-row");
            var t = new Toggle { value = value };
            t.RegisterValueChangedCallback(e => onChange(e.newValue));
            var lbl = l10n.Text(new Label(), key);
            lbl.AddToClassList("pop-toggle-label");
            lbl.RegisterCallback<ClickEvent>(e => t.value = !t.value);
            row.Add(t);
            row.Add(lbl);
            parent.Add(row);
            return t;
        }

        // -------------------------------------------------------------- 表示の更新
        void DrawSelfBand()
        {
            var latest = SelfUpdate.Latest;
            selfBand.style.display = latest != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (latest == null) return;
            selfText.text = Txt.F(InstalledAsPackage ? "self_new_vcc" : "self_new", latest);
            selfButton.style.display = InstalledAsPackage ? DisplayStyle.None : DisplayStyle.Flex;
            selfButton.text = Txt.Tr(SelfUpdate.File != null ? "self_import" : "self_open");
            selfButton.tooltip = SelfUpdate.File != null ? Disp(SelfUpdate.File) : Txt.Tr("tip_self_open");
        }

        // 最新版の番号を調べて、あればダウンロード済みかどうかも調べる
        void CheckSelf()
        {
            Action redraw = () => { if (this != null && selfBand != null) DrawSelfBand(); };
            SelfUpdate.Check(() => { redraw(); if (this != null) CheckSelf(); });
            if (!InstalledAsPackage) SelfUpdate.Search(cfg.watchFolder, redraw);
        }

        void RefreshAll()
        {
            if (sourcesBox == null) return;
            DrawSelfBand();
            CheckSelf();
            if (!string.IsNullOrEmpty(selectedPresetId) && SelectedPreset == null) SelectPreset("");
            RefreshCandidates();
            DrawSources();
            DrawStatus();
            DrawPresets();

            outputPathLabel.text = string.IsNullOrEmpty(cfg.outputPath) ? Txt.Tr("not_set") : Disp(cfg.outputPath);
            outputPathLabel.tooltip = Disp(cfg.outputPath);
            watchPathLabel.text = string.IsNullOrEmpty(cfg.watchFolder) ? Txt.Tr("not_set") : Disp(cfg.watchFolder);
            watchPathLabel.tooltip = Disp(cfg.watchFolder);
            selfToggle.SetValueWithoutNotify(cfg.includeSelf);
            interactiveToggle.SetValueWithoutNotify(interactiveImport);
        }

        void DrawSources()
        {
            sourcesBox.Clear();
            bool empty = cfg.sources.Count == 0;
            dropZone.text = Txt.Tr(empty ? "drop_big" : "drop_compact");
            dropZone.EnableInClassList("pop-drop--big", empty);

            for (int i = 0; i < cfg.sources.Count; i++)
            {
                int idx = i;
                var s = cfg.sources[i];
                bool exists = File.Exists(s.path);

                var item = new VisualElement();
                item.AddToClassList("pop-item");
                if (!s.enabled) item.AddToClassList("pop-item--off");

                if (s.removed)
                {
                    item.AddToClassList("pop-item--removed");
                    var rrow = Row();
                    var rname = new Label(VersionUtil.RowName(s.path)) { tooltip = Disp(s.path) };
                    rname.AddToClassList("pop-item-name");
                    rrow.Add(rname);
                    var undo = new Button(() => UndoRemove(idx)) { text = Txt.Tr("btn_undo_remove"), tooltip = Txt.Tr("tip_undo_remove") };
                    undo.AddToClassList("pop-btn-sm");
                    undo.AddToClassList("pop-btn-sm--undo");
                    rrow.Add(undo);
                    item.Add(rrow);
                    sourcesBox.Add(item);
                    continue;
                }

                var row = Row();
                var handle = new Label("≡") { tooltip = Txt.Tr("tip_drag") };
                handle.AddToClassList("pop-handle");
                RegisterRowDrag(handle, idx);
                row.Add(handle);
                var t = new Toggle { value = s.enabled, tooltip = Txt.Tr("tip_enabled") };
                t.RegisterValueChangedCallback(e => { s.enabled = e.newValue; Save(); RefreshAll(); });
                row.Add(t);

                var name = new Label(VersionUtil.RowName(s.path) + (exists ? "" : Txt.Tr("missing_suffix")));
                name.tooltip = Disp(s.path);
                name.AddToClassList("pop-item-name");
                if (!exists) name.AddToClassList("pop-item-name--missing");
                row.Add(name);

                // 見つからないファイルは「場所を選び直す」、あるファイルは「差し替え」
                // 追加したばかりでプロジェクトに入っていないものは、一度だけ「インポート」になる
                bool import = exists && CanImportNew(s);
                var rep = new Button(() =>
                {
                    if (import) { PartialImport.Run(cfg.sources.Where(x => x.Live).ToList(), new List<BundlerSource> { s }); return; }
                    var p = PickPackage(s.path);
                    if (p != null) ResolveOne(p, real => SetSourcePath(s, real, ZipUtil.IsZip(p) ? Norm(p) : ""));
                })
                {
                    text = Txt.Tr(import ? "btn_import_one" : exists ? "btn_replace" : "btn_relocate"),
                    tooltip = Txt.Tr(import ? "tip_import_one" : exists ? "tip_replace" : "tip_relocate"),
                };
                rep.AddToClassList("pop-btn-sm");
                if (!exists) rep.AddToClassList("pop-btn-sm--warn");
                if (import) rep.AddToClassList("pop-btn-sm--sub");
                row.Add(rep);

                var del = new Button(() => RemoveSource(idx)) { text = "×", tooltip = Txt.Tr("tip_remove") };
                del.AddToClassList("pop-icon-btn");
                del.AddToClassList("pop-icon-btn--danger");
                row.Add(del);
                item.Add(row);

                string cand;
                if (newer.TryGetValue(s.path, out cand))
                {
                    var nrow = Row();
                    nrow.AddToClassList("pop-newer");
                    var nl = new Label(Txt.F("newer_label", Path.GetFileNameWithoutExtension(ZipUtil.IsRef(cand) ? ZipUtil.EntryOf(cand) : cand)));
                    nl.tooltip = Disp(ZipUtil.IsRef(cand) ? ZipUtil.ZipOf(cand) : cand);
                    nl.AddToClassList("pop-newer-label");
                    nrow.Add(nl);
                    var use = new Button(() => ResolveOne(cand, real => SetSourcePath(s, real, ZipUtil.IsRef(cand) ? ZipUtil.ZipOf(cand) : ""))) { text = Txt.Tr("btn_use_newer") };
                    use.AddToClassList("pop-btn-sm");
                    use.AddToClassList("pop-btn-sm--sub");
                    nrow.Add(use);
                    item.Add(nrow);
                }
                sourcesBox.Add(item);
            }

        }

        // 追加したばかりの行が、開いているプロジェクトに入っていないか（true: 入っていない / null: 確認中・分からない）
        readonly HashSet<string> recheck = new HashSet<string>();
        readonly Dictionary<string, bool?> notInstalled = new Dictionary<string, bool?>();

        bool CanImportNew(BundlerSource s)
        {
            if (!s.fresh || !SelectedSources().Contains(s)) return false;
            bool? state;
            bool known = notInstalled.TryGetValue(s.path, out state);
            if (known && !recheck.Remove(s.path)) return state == true;
            if (!known) notInstalled[s.path] = null;
            CheckNew(s);
            return state == true;
        }

        async void CheckNew(BundlerSource s)
        {
            try
            {
                var list = await new UpdateCheck().Run(new List<BundlerSource> { s }, cfg.watchFolder, () => this == null);
                if (list == null || list[0].verdict == null) return;
                bool missing = list[0].verdict.kind == UpdateJudge.Kind.NotInstalled;
                bool vcc = list[0].verdict.vcc;   // 二重に入らないよう「インポート」は出さない
                notInstalled[s.path] = missing && !vcc;
                if (vcc) { if (sourcesBox != null && dragFrom < 0) DrawSources(); }
                else if (!missing) ClearFresh(new[] { s.id });
                else if (sourcesBox != null && dragFrom < 0) DrawSources();
            }
            catch (Exception e) { Debug.LogWarning("[PackageBundler] " + Txt.F("upd_error", e.Message)); }
        }

        /// <summary>プロジェクトに入ったので「インポート」を「差し替え」に戻す</summary>
        internal static void ClearFresh(IEnumerable<string> ids)
        {
            var set = new HashSet<string>(ids);
            var cfg = BundlerConfigStore.Load();
            var hit = cfg.sources.Where(x => x.fresh && set.Contains(x.id)).ToList();
            if (hit.Count == 0) return;
            foreach (var x in hit) x.fresh = false;
            BundlerConfigStore.Save(cfg);
            foreach (var w in Resources.FindObjectsOfTypeAll<UnityPackageBundler>()) w.Reload();
        }

        void DrawStatus()
        {
            // 作成ボタンが状態を表す: 初回は「作成」、変更があれば「変更を保存」、保存済みなら押せない
            bool built = !string.IsNullOrEmpty(cfg.outputPath) && File.Exists(cfg.outputPath);
            // 外した行が残っている間は「変更を保存」のまま（保存で一覧から消える）
            bool pendingRemove = cfg.sources.Any(x => x.removed);
            bool upToDate = built && SameAsBuilt(cfg) && !pendingRemove && !SelfOutdated(cfg);
            bool canBuild = (cfg.sources.Any(x => x.Live) || pendingRemove) && !string.IsNullOrEmpty(cfg.outputPath);

            buildButton.text = Txt.Tr(!built ? "btn_build_new" : upToDate ? "btn_build_done" : "btn_build_save");
            buildButton.SetEnabled(canBuild && !upToDate);
            buildButton.EnableInClassList("pop-btn--done", upToDate);
            buildButton.tooltip = string.IsNullOrEmpty(cfg.outputPath) ? Txt.Tr("st_no_output") : "";
            if (BundleJob.Running)
            {
                buildButton.SetEnabled(false);
                buildButton.EnableInClassList("pop-btn--done", false);
            }
            DrawJob();
            revealButton.style.display = File.Exists(cfg.outputPath) ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void DrawPresets()
        {
            var preset = SelectedPreset;
            bool isAll = preset == null;
            nameLabel.text = Txt.Tr(renaming ? "lbl_rename" : "lbl_new_name");

            // プルダウン
            var choices = new List<string> { Txt.Tr("preset_all") };
            choices.AddRange(cfg.presets.Select(p => p.name));
            presetDropdown.choices = choices;
            presetDropdown.SetValueWithoutNotify(isAll ? choices[0] : preset.name);

            renameButton.SetEnabled(!isAll);
            deleteButton.SetEnabled(!isAll);
            allOnButton.SetEnabled(!isAll);
            allOffButton.SetEnabled(!isAll);
            allRow.style.display = isAll ? DisplayStyle.None : DisplayStyle.Flex;
            presetHint.text = isAll ? Txt.Tr("hint_all") : Txt.F("hint_autosave", preset.name);

            // チェック一覧
            presetChecks.Clear();
            var enabledSources = cfg.sources.Where(x => x.Live).ToList();
            if (enabledSources.Count == 0)
            {
                var none = new Label(Txt.Tr("no_enabled"));
                none.AddToClassList("pop-note");
                presetChecks.Add(none);
            }
            foreach (var s in enabledSources)
            {
                var src = s;
                var row = Row();
                row.AddToClassList("pop-check-row");
                bool on = isAll || !preset.off.Contains(src.id);
                var t = new Toggle { value = on };
                t.SetEnabled(!isAll);
                t.RegisterValueChangedCallback(e =>
                {
                    var p = SelectedPreset;
                    if (p == null) return;
                    if (e.newValue) p.off.Remove(src.id);
                    else if (!p.off.Contains(src.id)) p.off.Add(src.id);
                    Save();
                    UpdateImportButton();
                    row.EnableInClassList("pop-check-row--off", !e.newValue);
                });
                var lbl = new Label(VersionUtil.RowName(src.path));
                lbl.tooltip = Disp(src.path);
                lbl.AddToClassList("pop-toggle-label");
                if (!isAll) lbl.RegisterCallback<ClickEvent>(e => t.value = !t.value);
                row.Add(t);
                row.Add(lbl);
                row.EnableInClassList("pop-check-row--off", !on);
                presetChecks.Add(row);
            }
            UpdateImportButton();
        }

        void UpdateImportButton()
        {
            var preset = SelectedPreset;
            int count = SelectedSources().Count;
            importCountLabel.text = Txt.F("import_count", cfg.sources.Count(x => x.Live), count);
            importButton.text = Txt.F("btn_import", preset == null ? Txt.Tr("preset_all") : preset.name, count);
            importButton.SetEnabled(count > 0 && !string.IsNullOrEmpty(cfg.outputPath) && !BundleJob.Running);
            DrawJob();
        }

        /// <summary>裏で書き出している間は、押したボタンの場所に進み具合のバーを出す</summary>
        void DrawJob()
        {
            DrawBar(buildButton, saveBar, "job_save");
            DrawBar(importButton, importBar, "job_import");
        }

        static void DrawBar(Button button, VisualElement bar, string key)
        {
            if (button == null || bar == null) return;
            bool on = BundleJob.Running && BundleJob.Key == key;
            button.style.display = on ? DisplayStyle.None : DisplayStyle.Flex;
            bar.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (on) bar[0].style.width = Length.Percent(BundleJob.Value * 100);
        }

        List<BundlerSource> SelectedSources()
        {
            var preset = SelectedPreset;
            return cfg.sources.Where(s => s.Live && (preset == null || !preset.off.Contains(s.id))).ToList();
        }

        void ShowBadge()
        {
            badge.RemoveFromClassList("pop-badge--show");
            badge.style.display = DisplayStyle.Flex;
            badge.schedule.Execute(() => badge.AddToClassList("pop-badge--show")).StartingIn(20);
            badge.schedule.Execute(() => badge.RemoveFromClassList("pop-badge--show")).StartingIn(2500);
            badge.schedule.Execute(() => badge.style.display = DisplayStyle.None).StartingIn(2800);
        }

        // -------------------------------------------------------------- プリセット操作
        void ShowNameRow(bool rename)
        {
            renaming = rename;
            var preset = SelectedPreset;
            if (rename && preset == null) return;
            nameLabel.text = Txt.Tr(rename ? "lbl_rename" : "lbl_new_name");
            nameField.SetValueWithoutNotify(rename ? preset.name : "");
            nameRow.style.display = DisplayStyle.Flex;
            nameField.schedule.Execute(() => nameField.Focus()).StartingIn(10);
        }

        void HideNameRow()
        {
            renaming = false;
            if (nameRow != null) nameRow.style.display = DisplayStyle.None;
        }

        void ConfirmName()
        {
            string name = (nameField.value ?? "").Trim();
            if (name.Length == 0) return;
            var current = SelectedPreset;
            bool dup = name == Txt.T["preset_all"][0] || name == Txt.T["preset_all"][1] ||
                       cfg.presets.Any(p => p.name == name && !(renaming && p == current));
            if (dup)
            {
                EditorUtility.DisplayDialog(Txt.Tr("dlg_title"), Txt.Tr("dlg_name_dup"), Txt.Tr("dlg_ok"));
                return;
            }

            if (renaming && current != null)
            {
                current.name = name;
            }
            else
            {
                var p = new ImportPreset { id = Guid.NewGuid().ToString("N"), name = name };
                if (current != null) p.off = new List<string>(current.off); // 今のチェックをコピー
                cfg.presets.Add(p);
                SelectPreset(p.id);
            }
            Save();
            HideNameRow();
            RefreshAll();
        }

        void DeletePreset()
        {
            var p = SelectedPreset;
            if (p == null) return;
            if (!EditorUtility.DisplayDialog(Txt.Tr("dlg_title"), Txt.F("dlg_preset_del", p.name),
                    Txt.Tr("dlg_btn_delete"), Txt.Tr("dlg_cancel"))) return;
            cfg.presets.Remove(p);
            SelectPreset("");
            Save();
            HideNameRow();
            RefreshAll();
        }

        void SetAll(bool on)
        {
            var p = SelectedPreset;
            if (p == null) return;
            p.off.Clear();
            if (!on) p.off.AddRange(cfg.sources.Select(s => s.id));   // 「まとめる」タブでオフのものも
            Save();
            RefreshAll();
        }

        // -------------------------------------------------------------- 行のドラッグ並べ替え
        void RegisterRowDrag(VisualElement handle, int index)
        {
            handle.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                dragFrom = index;
                dragTo = index;
                handle.CapturePointer(e.pointerId);
                sourcesBox[index].AddToClassList("pop-item--dragging");
                e.StopPropagation();
            });
            handle.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (dragFrom < 0 || !handle.HasPointerCapture(e.pointerId)) return;
                int count = sourcesBox.childCount;
                int target = count;
                for (int i = 0; i < count; i++)
                {
                    if (e.position.y < sourcesBox[i].worldBound.center.y) { target = i; break; }
                }
                dragTo = target;
                for (int i = 0; i < count; i++)
                {
                    sourcesBox[i].EnableInClassList("pop-item--insert-before", i == target);
                    sourcesBox[i].EnableInClassList("pop-item--insert-after", target == count && i == count - 1);
                }
            });
            handle.RegisterCallback<PointerUpEvent>(e =>
            {
                if (dragFrom < 0) return;
                int from = dragFrom, to = dragTo;
                dragFrom = -1;
                handle.ReleasePointer(e.pointerId);
                FinishRowDrag(from, to);
            });
            handle.RegisterCallback<PointerCaptureOutEvent>(e =>
            {
                if (dragFrom >= 0) { dragFrom = -1; RefreshAll(); }
            });
        }

        void FinishRowDrag(int from, int to)
        {
            if (to > from) to--;
            if (from >= 0 && to >= 0 && to < cfg.sources.Count && to != from)
            {
                var item = cfg.sources[from];
                cfg.sources.RemoveAt(from);
                cfg.sources.Insert(to, item);
                Save();
            }
            RefreshAll();
        }

        // -------------------------------------------------------------- パッケージ操作
        void RemoveSource(int idx)
        {
            if (idx < 0 || idx >= cfg.sources.Count) return;
            cfg.sources[idx].removed = true;   // 保存するまでは一覧に半透明で残す
            Save();
            RefreshAll();
        }

        void UndoRemove(int idx)
        {
            if (idx < 0 || idx >= cfg.sources.Count) return;
            cfg.sources[idx].removed = false;
            Save();
            RefreshAll();
        }

        /// <summary>保存したときに、外した行を一覧とプリセットから本当に消す。</summary>
        void PurgeRemoved()
        {
            var gone = new HashSet<string>(cfg.sources.Where(x => x.removed).Select(x => x.id));
            if (gone.Count == 0) return;
            cfg.sources.RemoveAll(x => x.removed);
            foreach (var p in cfg.presets) p.off.RemoveAll(id => gone.Contains(id));
            Save();
            CleanupExtracted();
        }

        void RegisterDrop(VisualElement area)
        {
            area.RegisterCallback<DragUpdatedEvent>(e =>
            {
                if (DroppedPackages().Length == 0) return;
                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                ShowDropOverlay(true);
            });
            area.RegisterCallback<DragLeaveEvent>(e =>
            {
                // 子要素の間を移動しただけでは消さない。ウィンドウの外に出たら消す
                if (!area.worldBound.Contains(e.mousePosition)) ShowDropOverlay(false);
            });
            area.RegisterCallback<DragExitedEvent>(e => ShowDropOverlay(false));
            area.RegisterCallback<DragPerformEvent>(e =>
            {
                ShowDropOverlay(false);
                var files = DroppedPackages();
                if (files.Length == 0) return;
                DragAndDrop.AcceptDrag();
                if (currentTab != 0) SelectTab(0);
                foreach (var f in files.Reverse()) AddFile(f);   // 一番上に足していくので、逆から入れると元の順に並ぶ
            });
        }

        void ShowDropOverlay(bool on)
        {
            dropOverlay.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (on) dropOverlay.BringToFront();
        }

        static string[] DroppedPackages()
        {
            return (DragAndDrop.paths ?? new string[0])
                .Where(p => p.EndsWith(".unitypackage", StringComparison.OrdinalIgnoreCase) || ZipUtil.IsZip(p))
                .ToArray();
        }

        /// <summary>.unitypackage はそのまま、zip は中の .unitypackage を取り出して登録する。</summary>
        void AddFile(string path)
        {
            if (!ZipUtil.IsZip(path)) { AddSource(path); return; }
            List<string> refs;
            if (!TryListZip(path, out refs)) return;
            if (refs.Count == 1) { AddExtracted(refs, path); return; }
            ZipPickWindow.Show(path, refs, false, picked => AddExtracted(picked, path));
        }

        void AddExtracted(List<string> refs, string zip)
        {
            cfg = BundlerConfigStore.Load();   // 選択画面を出している間に、一覧が変わっていることがある
            foreach (var r in Enumerable.Reverse(refs))
            {
                string real;
                if (!TryExtract(r, out real)) continue;
                AddSource(real, Norm(zip));
            }
            ReloadAll();
        }

        /// <summary>1 つだけ使う場面（差し替え・更新版）。zip なら取り出してから渡す。</summary>
        void ResolveOne(string path, Action<string> use)
        {
            if (ZipUtil.IsRef(path))
            {
                string real;
                if (TryExtract(path, out real)) use(real);
                return;
            }
            if (!ZipUtil.IsZip(path)) { use(path); return; }
            List<string> refs;
            if (!TryListZip(path, out refs)) return;
            Action<List<string>> pick = picked =>
            {
                string real;
                if (picked.Count > 0 && TryExtract(picked[0], out real)) use(real);
            };
            if (refs.Count == 1) pick(refs);
            else ZipPickWindow.Show(path, refs, true, pick);
        }

        /// <summary>差し替える前に、今の版の中身を覚えておく（プロジェクトに入っている版を見分けるため）</summary>
        static void KeepVersion(BundlerSource s)
        {
            try
            {
                if (!File.Exists(s.path) || VersionStore.Has(s.id, s.path)) return;
                EditorUtility.DisplayProgressBar(Txt.Tr("dlg_title"), Txt.F("prog_scan", Path.GetFileName(s.path)), 0.5f);
                VersionStore.Remember(s.id, s.path);
            }
            catch (Exception) { /* 覚えられなくても差し替えはできる */ }
            finally { EditorUtility.ClearProgressBar(); }
        }

        void SetSourcePath(BundlerSource s, string real, string origin)
        {
            // 選択画面を出している間に一覧が読み直されていることがあるので、今の一覧の同じ行を使う
            cfg = BundlerConfigStore.Load();
            s = cfg.sources.FirstOrDefault(x => x.id == s.id);
            if (s != null && cfg.sources.Any(x => x != s && !x.removed && SamePath(x.path, real)))
            {
                EditorUtility.DisplayDialog(Txt.Tr("dlg_title"), Txt.Tr("dlg_dup"), Txt.Tr("dlg_ok"));
                s = null;
            }
            if (s != null)
            {
                KeepVersion(s);
                s.path = Norm(real);
                s.origin = origin ?? "";
                Save();
            }
            CleanupExtracted();
            RefreshAll();
            ReloadAll();
        }

        bool TryListZip(string zip, out List<string> refs)
        {
            refs = null;
            try { refs = ZipUtil.ListPackages(zip); }
            catch (Exception e)
            {
                EditorUtility.DisplayDialog(Txt.Tr("dlg_title"), Txt.F("zip_fail", Path.GetFileName(zip), e.Message), Txt.Tr("dlg_ok"));
                return false;
            }
            if (refs.Count == 0)
            {
                EditorUtility.DisplayDialog(Txt.Tr("dlg_title"), Txt.F("zip_none", Path.GetFileName(zip)), Txt.Tr("dlg_ok"));
                return false;
            }
            return true;
        }

        static bool TryExtract(string zipRef, out string real)
        {
            real = null;
            try { real = ZipUtil.Extract(zipRef); return true; }
            catch (Exception e)
            {
                EditorUtility.DisplayDialog(Txt.Tr("dlg_title"), Txt.F("zip_fail", Path.GetFileName(ZipUtil.ZipOf(zipRef)), e.Message), Txt.Tr("dlg_ok"));
                return false;
            }
        }

        void CleanupExtracted()
        {
            ZipUtil.Cleanup(cfg.sources.Select(x => x.path));
        }

        /// <summary>一覧のパッケージのうち、元のファイル（プロジェクトから書き出したものではない）</summary>
        List<string> OriginCandidates()
        {
            var projectDir = Path.Combine(ZipUtil.ExtractRoot, "_Project");
            return cfg.sources
                .Where(x => !x.removed && File.Exists(x.path) && !x.path.StartsWith(Path.GetFullPath(projectDir), StringComparison.OrdinalIgnoreCase))
                .Select(x => x.path).ToList();
        }

        /// <summary>
        /// 選んだフォルダを 1 つずつ .unitypackage にして一覧に登録する。
        /// 書き出したものはフォルダ名になりバージョン表記が消えるので、ファイル名ではなく中身で一覧と比べる:
        /// 中身がすべて同じパッケージがあれば追加しない／一部だけ違えば別バージョンとして聞く。
        /// </summary>
        void AddFromProject(List<ProjectPickWindow.Pick> picks)
        {
            if (picks == null || picks.Count == 0) return;
            cfg = BundlerConfigStore.Load();   // 選択画面を出している間に、一覧が変わっていることがある
            var dir = Path.Combine(ZipUtil.ExtractRoot, "_Project");
            var skipped = new List<string>();
            int added = 0;   // 新しく追加したものは、選んだ順のまま一番上に入れる
            try
            {
                Directory.CreateDirectory(dir);
                for (int i = 0; i < picks.Count; i++)
                {
                    var name = picks[i].name;
                    EditorUtility.DisplayProgressBar(Txt.Tr("proj_title"), Txt.F("proj_exporting", name), (float)i / picks.Count);
                    var tmp = Path.Combine(Path.GetTempPath(), "PackageBundler_" + Guid.NewGuid().ToString("N") + ".unitypackage");
                    var dst = Norm(Path.Combine(dir, ZipUtil.Safe(name) + ".unitypackage"));
                    AssetDatabase.ExportPackage(picks[i].assetPaths, tmp, ExportPackageOptions.Recurse);
                    if (!File.Exists(tmp)) continue;

                    EditorUtility.DisplayProgressBar(Txt.Tr("proj_title"), Txt.F("proj_comparing", name), (i + 0.5f) / picks.Count);
                    var mine = OriginIndex.ToMap(OriginIndex.ReadOnce(tmp));
                    if (mine.Count == 0) { File.Delete(tmp); continue; }

                    // 一覧のパッケージと中身を比べる
                    BundlerSource same = null, near = null;
                    int nearShared = 0;
                    foreach (var src in cfg.sources.Where(x => !x.removed && File.Exists(x.path)))
                    {
                        Dictionary<Guid, ulong> theirs;
                        try { theirs = OriginIndex.ToMap(OriginIndex.Get(src.path)); }
                        catch (Exception) { continue; }
                        int shared = 0, equal = 0;
                        foreach (var kv in mine)
                        {
                            ulong h;
                            if (!theirs.TryGetValue(kv.Key, out h)) continue;
                            shared++;
                            if (h == kv.Value) equal++;
                        }
                        if (equal == mine.Count) { same = src; break; }
                        if (shared > nearShared) { nearShared = shared; near = src; }
                    }

                    if (same != null)
                    {
                        File.Delete(tmp);
                        skipped.Add("・" + name + "（→ " + Path.GetFileNameWithoutExtension(same.path) + "）");
                        continue;
                    }

                    // 前に同じフォルダから書き出したものが一覧にあれば、それを新しい中身にする
                    // 別のプロジェクトの、名前が同じだけの別物なら、上書きしないで番号を付ける
                    BundlerSource prev;
                    for (int k = 2; ; k++)
                    {
                        prev = cfg.sources.FirstOrDefault(x => SamePath(x.path, dst));
                        if (prev == null || SameContents(prev.path, mine)) break;
                        dst = Norm(Path.Combine(dir, ZipUtil.Safe(name) + " (" + k + ").unitypackage"));
                    }
                    if (prev != null)
                    {
                        KeepVersion(prev);
                        MoveInto(tmp, dst);
                        prev.removed = false;
                        if (!string.IsNullOrEmpty(picks[i].origin)) prev.origin = picks[i].origin;
                        Save();
                        continue;
                    }

                    // 半分以上のファイルが同じ GUID なら、同じツールの別バージョンとして聞く
                    if (near != null && nearShared * 2 >= mine.Count)
                    {
                        EditorUtility.ClearProgressBar();
                        int choice = EditorUtility.DisplayDialogComplex(Txt.Tr("dlg_title"),
                            Txt.F("proj_other_ver", name, Path.GetFileNameWithoutExtension(near.path)),
                            Txt.Tr("dlg_btn_replace"), Txt.Tr("proj_btn_skip"), Txt.Tr("dlg_btn_add_sep"));
                        if (choice == 1) { File.Delete(tmp); continue; }
                        MoveInto(tmp, dst);
                        if (choice == 0)
                        {
                            KeepVersion(near);
                            near.path = dst;
                            near.origin = picks[i].origin ?? "";
                            Save();
                        }
                        else
                        {
                            cfg.sources.Insert(added++, new BundlerSource { id = Guid.NewGuid().ToString("N"), path = dst, origin = picks[i].origin ?? "" });
                            Save();
                        }
                        continue;
                    }

                    MoveInto(tmp, dst);
                    cfg.sources.Insert(added++, new BundlerSource { id = Guid.NewGuid().ToString("N"), path = dst, origin = picks[i].origin ?? "" });
                    Save();
                }
            }
            catch (Exception e)
            {
                EditorUtility.ClearProgressBar();
                EditorUtility.DisplayDialog(Txt.Tr("dlg_title"), e.Message, Txt.Tr("dlg_ok"));
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            CleanupExtracted();
            RefreshAll();
            if (currentTab != 0) SelectTab(0);
            if (added > 0) ScrollToTop();
            ReloadAll();
            if (skipped.Count > 0)
                EditorUtility.DisplayDialog(Txt.Tr("dlg_title"), Txt.F("proj_skipped", string.Join("\n", skipped)), Txt.Tr("dlg_ok"));
        }

        /// <summary>path が、同じフォルダを前に書き出したものと言えるか（ファイルの半分以上が同じ GUID）</summary>
        static bool SameContents(string path, Dictionary<Guid, ulong> mine)
        {
            if (!File.Exists(path)) return true;   // もうないので、失うものもない
            try
            {
                var old = OriginIndex.ToMap(OriginIndex.Get(path));
                return mine.Keys.Count(old.ContainsKey) * 2 >= Math.Min(mine.Count, old.Count);
            }
            catch (Exception) { return false; }
        }

        static void MoveInto(string tmp, string dst)
        {
            if (File.Exists(dst)) File.Delete(dst);
            File.Move(tmp, dst);
        }

        void AddSource(string path, string origin = "")
        {
            path = Norm(path);
            var already = cfg.sources.FirstOrDefault(s => SamePath(s.path, path));
            if (already != null)
            {
                // ×で外したものを入れ直したときも、新しく追加したのと同じに扱う
                already.removed = false;
                already.fresh = true;
                cfg.sources.Remove(already);
                cfg.sources.Insert(0, already);
                notInstalled.Remove(already.path);
                Save();
                RefreshAll();
                ScrollToTop();
                return;
            }
            if (SamePath(path, cfg.outputPath))
            {
                EditorUtility.DisplayDialog(Txt.Tr("dlg_title"), Txt.Tr("dlg_self_add"), Txt.Tr("dlg_ok"));
                return;
            }

            bool isNew = false;
            var stem = VersionUtil.Stem(path);
            var same = stem.Length >= 2 ? cfg.sources.FirstOrDefault(s => !s.removed && VersionUtil.Stem(s.path) == stem && !ZipUtil.IsSibling(path, s.path)) : null;
            if (same != null && EditorUtility.DisplayDialog(Txt.Tr("dlg_title"),
                    Txt.F("dlg_other_ver", VersionUtil.RowName(path), VersionUtil.RowName(same.path)),
                    Txt.Tr("dlg_btn_replace"), Txt.Tr("dlg_btn_add_sep")))
            {
                KeepVersion(same);
                same.path = path;
                same.origin = origin;
            }
            else
            {
                cfg.sources.Insert(0, new BundlerSource { id = Guid.NewGuid().ToString("N"), path = path, origin = origin, fresh = true });
                isNew = true;
            }
            Save();
            CleanupExtracted();
            RefreshAll();
            if (isNew) ScrollToTop();   // 差し替えたときは、見ていた場所のまま
        }

        void ScrollToTop() { if (scroll != null) scroll.scrollOffset = Vector2.zero; }

        async System.Threading.Tasks.Task<bool> DoBuild()
        {
            if (BundleJob.Running) return false;
            // 中身は保存済みと同じで、外した行を片付けるだけなら作り直さない
            bool built = !string.IsNullOrEmpty(cfg.outputPath) && File.Exists(cfg.outputPath);
            bool same = built && SameAsBuilt(cfg) && !SelfOutdated(cfg);
            if (same || !cfg.sources.Any(x => x.Live))
            {
                PurgeRemoved();
                RefreshAll();
                if (same) ShowBadge();
                else if (built) EditorUtility.DisplayDialog(Txt.Tr("dlg_title"), Txt.Tr("dlg_no_live"), Txt.Tr("dlg_ok"));
                return true;
            }

            // 上にあるほど優先 = 合成では最後に重ねる
            var srcs = cfg.sources.Where(s => s.Live).Select(s => s.path).Reverse().ToList();
            // 保存している間に一覧が変わることがあるので、始めたときの内容で記録する（変わっていれば「変更を保存」に戻る）
            string outPath = cfg.outputPath, signature = Signature();
            var removed = new HashSet<string>(cfg.sources.Where(x => x.removed).Select(x => x.id));
            var log = await BuildTo(cfg, srcs, outPath, "job_save");
            if (log == null) return false;
            Record(signature, outPath, removed, null);
            if (this != null) ShowBadge();
            return true;
        }

        /// <summary>保存できたことを記録する。保存している間に変わったところは残す</summary>
        static void Record(string signature, string outPath, HashSet<string> removed, Action<BundlerConfig> change)
        {
            var cfg = BundlerConfigStore.Load();
            if (change != null) change(cfg);
            cfg.lastBuildSignature = signature;
            cfg.lastBuildOutput = outPath;
            cfg.bundledSelf = InstalledAsPackage ? "" : Version;
            var gone = new HashSet<string>(cfg.sources.Where(x => x.removed && removed.Contains(x.id)).Select(x => x.id));
            cfg.sources.RemoveAll(x => gone.Contains(x.id));
            foreach (var p in cfg.presets) p.off.RemoveAll(id => gone.Contains(id));
            BundlerConfigStore.Save(cfg);
            ZipUtil.Cleanup(cfg.sources.Select(x => x.path));
            ReloadAll();
        }

        /// <summary>srcs を合成して、裏で outPath に書き出す。結果のログを返す（できなかったら知らせて null）</summary>
        /// <param name="key">job_save（まとめパッケージの保存）か job_import（インポートの準備）</param>
        /// <param name="prepare">書き出す前に裏で行うこと（zip から取り出して srcs を置き換えるなど）</param>
        static async System.Threading.Tasks.Task<string> BuildTo(BundlerConfig cfg, List<string> srcs, string outPath, string key, Action prepare = null,
            HashSet<int> only = null, HashSet<string> skip = null)
        {
            if (srcs.Count == 0 || BundleJob.Running) return null;

            var files = srcs.Where(p => !ZipUtil.IsRef(p)).ToList();
            var missing = files.Where(p => !File.Exists(p)).ToList();
            string problem = missing.Count > 0 ? Txt.F("dlg_missing", string.Join("\n", missing.Select(Path.GetFileName).ToArray()))
                : string.IsNullOrEmpty(outPath) ? Txt.Tr("st_no_output")
                : files.Any(p => SamePath(p, outPath)) ? Txt.Tr("dlg_out_in_list") : null;
            if (problem != null)
            {
                EditorUtility.DisplayDialog(Txt.Tr("dlg_title"), problem, Txt.Tr("dlg_ok"));
                return null;
            }

            try
            {
                string outFull = Norm(outPath);
                Directory.CreateDirectory(Path.GetDirectoryName(outFull));
                var extras = cfg.includeSelf && !InstalledAsPackage ? GetSelfAssets() : null;
                var job = BundleJob.Run(key, () =>
                {
                    if (prepare != null) prepare();
                    return Bundler.Build(srcs, outFull, extras, BundleJob.Report, only, skip, temporary: key == "job_import");
                });
                RefreshButtons();
                var log = await job;
                Debug.Log("[PackageBundler]\n" + log);
                return log;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Txt.Tr("dlg_title"), Txt.F("dlg_build_fail", e.Message), Txt.Tr("dlg_ok"));
                ReloadAll();
                return null;
            }
        }

        static void ReloadAll() { foreach (var w in Resources.FindObjectsOfTypeAll<UnityPackageBundler>()) w.Reload(); }

        static void RefreshButtons()
        {
            foreach (var w in Resources.FindObjectsOfTypeAll<UnityPackageBundler>())
                if (w.sourcesBox != null) { w.DrawStatus(); w.UpdateImportButton(); }
        }

        async void ImportToProject()
        {
            var enabledSources = cfg.sources.Where(s => s.Live).ToList();
            var selected = SelectedSources();
            if (selected.Count == 0) return;

            if (selected.Count < enabledSources.Count)
            {
                // 一部だけ: 選んだものだけで一時パッケージを作ってインポート
                var tmp = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/PackageBundler_Selected.unitypackage"));
                // 選んでいないパッケージの方が優先されるファイルは、プロジェクトにもうあるなら入れない（古い中身で上書きしないため）
                var srcs = selected.Select(s => s.path).Reverse().ToList();
                var order = enabledSources.Where(s => File.Exists(s.path) || selected.Contains(s)).Select(s => s.path).Reverse().ToList();
                var picked = new HashSet<int>(srcs.Select(p => order.IndexOf(p)));
                var inProject = new HashSet<string>(AssetDatabase.GetAllAssetPaths().Select(AssetDatabase.AssetPathToGUID));
                var only = new HashSet<int>();
                var skip = new HashSet<string>();
                var built = await BuildTo(cfg, srcs, tmp, "job_import", () =>
                {
                    var plan = PartialImport.Plan(order, picked, inProject.Contains);
                    srcs.Clear(); srcs.AddRange(plan.sources);
                    only.UnionWith(plan.only); skip.UnionWith(plan.skip);
                }, only, skip);
                RefreshButtons();
                if (built == null) return;
                ImportLog.Begin(tmp, selected);
                AssetDatabase.ImportPackage(tmp, interactiveImport);
                return;
            }

            bool upToDate = File.Exists(cfg.outputPath) && SameAsBuilt(cfg) && !SelfOutdated(cfg);
            if (!upToDate)
            {
                int r = EditorUtility.DisplayDialogComplex(Txt.Tr("dlg_title"),
                    Txt.Tr("dlg_outdated"),
                    Txt.Tr("dlg_btn_rebuild"), Txt.Tr("dlg_cancel"),
                    File.Exists(cfg.outputPath) ? Txt.Tr("dlg_btn_anyway") : "");
                if (r == 1) return;
                if (r == 0 && !await DoBuild()) return;
            }
            if (!File.Exists(cfg.outputPath)) return;
            // 「このままインポート」で古いまとめを入れたときは、今の一覧の版が入ったわけではないので記録しない
            if (SameAsBuilt(cfg)) ImportLog.Begin(cfg.outputPath, selected);
            AssetDatabase.ImportPackage(cfg.outputPath, interactiveImport);
        }

        internal static bool InteractiveImport { get { return EditorPrefs.GetBool(PrefInteractive, true); } }

        /// <summary>このツールのフォルダ（スクリプトと USS）を、親フォルダごと同梱用に集める</summary>
        static List<Bundler.ExtraAsset> GetSelfAssets()
        {
            var list = new List<Bundler.ExtraAsset>();
            var path = ScriptPath();
            if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/"))
            {
                Debug.LogWarning("[PackageBundler] " + Txt.Tr("warn_self_skip"));
                return list;
            }

            var toolDir = (Path.GetDirectoryName(path) ?? "").Replace('\\', '/');
            var folders = new List<string>();
            var dir = toolDir;
            while (!string.IsNullOrEmpty(dir) && dir != "Assets")
            {
                folders.Insert(0, dir);
                dir = (Path.GetDirectoryName(dir) ?? "").Replace('\\', '/');
            }
            foreach (var f in folders) list.Add(MakeExtra(f, false));

            foreach (var file in Directory.GetFiles(Path.GetFullPath(toolDir)))
            {
                if (file.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                if (!File.Exists(file + ".meta")) continue;
                list.Add(MakeExtra(toolDir + "/" + Path.GetFileName(file), true));
            }
            return list;
        }

        static Bundler.ExtraAsset MakeExtra(string assetPath, bool isFile)
        {
            var full = Path.GetFullPath(assetPath);
            var x = new Bundler.ExtraAsset();
            x.guid = AssetDatabase.AssetPathToGUID(assetPath);
            x.pathname = assetPath;
            x.asset = isFile ? File.ReadAllBytes(full) : null;
            x.meta = File.ReadAllBytes(full + ".meta");
            return x;
        }

        /// <summary>まとめパッケージに入っているこのツールが、今の版より古いか（そのまま別のプロジェクトに入れると、古い版に戻ってしまう）</summary>
        static bool SelfOutdated(BundlerConfig cfg)
        {
            return cfg.includeSelf && !InstalledAsPackage && SelfUpdate.IsNewer(Version, cfg.bundledSelf);
        }

        /// <summary>まとめパッケージが作ってあって、保存していない変更がないか</summary>
        internal static bool IsSaved(BundlerConfig cfg)
        {
            return !string.IsNullOrEmpty(cfg.outputPath) && File.Exists(cfg.outputPath)
                && !cfg.sources.Any(x => x.removed) && SameAsBuilt(cfg);
        }

        /// <summary>このプロジェクトで選んでいるプリセットで入れるもの</summary>
        internal static List<BundlerSource> PresetSources(BundlerConfig cfg, out string presetName)
        {
            var id = EditorPrefs.GetString(PrefPreset, "");
            var preset = string.IsNullOrEmpty(id) ? null : cfg.presets.FirstOrDefault(p => p.id == id);
            presetName = preset == null ? Txt.Tr("preset_all") : preset.name;
            return cfg.sources.Where(s => s.Live && (preset == null || !preset.off.Contains(s.id))).ToList();
        }

        string Signature() { return Signature(cfg); }

        /// <summary>今の保存先に、今の一覧の中身で保存してあるか（保存先を変えたあとは、別のファイルなので false）</summary>
        internal static bool SameAsBuilt(BundlerConfig cfg)
        {
            return cfg.lastBuildSignature == Signature(cfg)
                && (string.IsNullOrEmpty(cfg.lastBuildOutput) || SamePath(cfg.lastBuildOutput, cfg.outputPath));
        }

        static string Signature(BundlerConfig cfg)
        {
            var sb = new StringBuilder();
            foreach (var s in cfg.sources.Where(x => x.Live))
            {
                sb.Append(s.path).Append('|');
                if (File.Exists(s.path))
                {
                    var fi = new FileInfo(s.path);
                    sb.Append(fi.Length).Append('|').Append(fi.LastWriteTimeUtc.Ticks);
                }
                sb.Append('\n');
            }
            sb.Append(cfg.includeSelf);
            return sb.ToString();
        }

        // -------------------------------------------------------------- 更新版の検出
        // 探す場所には zip がたくさんあることがあるので、裏で探して見つかったら表示を更新する。
        // 1. まず登録したパッケージと同じフォルダだけ（すぐ終わる） 2. 次に「更新版を探す場所」全体
        // 探している間に一覧が変わったら、終わってからもう一度探す（途中の結果は捨てない）
        readonly object scanLock = new object();
        [NonSerialized] bool scanning, rescan;   // 読み込み直すと裏の処理は消えるので、引き継がない
        Dictionary<string, string> scanResult;

        // 「更新版を探す場所」全体を探している間の進み具合（裏のスレッドから書き換える）
        static volatile bool scanFull;
        static volatile int scanDone, scanTotal;
        double scanShownSince = -1;
        const string ScannedKey = "PackageBundler.ScannedPlace";
        string scannedPlace;
        VisualElement scanOverlay, scanFill;
        Label scanPercent;

        // 「更新版を探す場所」の一覧は少しの間覚えておく（一覧を変えるたびに大きなフォルダを全部見直さない）
        static readonly object watchCacheLock = new object();
        static string watchCacheKey;
        static DateTime watchCacheTime;
        static List<string> watchCache;
        const double WatchCacheSeconds = 60;

        void RefreshCandidates()
        {
            if (cfg == null) return;
            lock (scanLock)
            {
                if (scanning) { rescan = true; return; }
                scanning = true;
                rescan = false;
            }
            StartScan();
        }

        static HashSet<string> Listed(BundlerConfig cfg)
        {
            var listed = new HashSet<string>(cfg.sources.Select(x => Norm(x.path)), StringComparer.OrdinalIgnoreCase);
            listed.Add(Norm(cfg.outputPath));
            foreach (var x in cfg.sources) if (!string.IsNullOrEmpty(x.origin)) listed.Add(Norm(x.origin));
            return listed;
        }

        /// <summary>ダウンロード済みで、まとめパッケージに入れていない更新版（一覧の「更新版？」と同じ探し方。裏で呼ぶ）</summary>
        internal static List<BundleUpdateWindow.Found> FindNewerDownloads(BundlerConfig cfg)
        {
            var live = cfg.sources.Where(x => x.Live).ToList();
            var newer = FindNewer(live.Select(x => new[] { x.path, x.origin ?? "" }).ToList(), Listed(cfg), cfg.watchFolder, false);
            // 今のファイルが見つからず、中身を比べられないものは、お知らせには出さない（一覧の行には出る）
            return live.Where(x => newer.ContainsKey(x.path) && File.Exists(x.path))
                .Select(x => new BundleUpdateWindow.Found { id = x.id, from = x.path, to = newer[x.path] }).ToList();
        }

        /// <summary>選んだ更新版に差し替えて、まとめパッケージを裏で作り直す。一覧を書き換えるのは、うまくいったあと</summary>
        internal static async System.Threading.Tasks.Task<bool> UpdateBundle(List<BundleUpdateWindow.Found> picked)
        {
            while (BundleJob.Running) await System.Threading.Tasks.Task.Delay(300);
            var cfg = BundlerConfigStore.Load();
            // お知らせを出している間に一覧が変わっていたら、その行には触らない
            picked = picked.Where(f => cfg.sources.Any(x => x.id == f.id && x.Live && SamePath(x.path, f.from))).ToList();
            if (picked.Count == 0) return true;

            string outPath = cfg.outputPath;
            var removed = new HashSet<string>();   // ×で外した行は「変更を保存」を押すまで残す（元に戻せるように）
            var live = cfg.sources.Where(x => x.Live).Reverse().ToList();
            var srcs = live.Select(x => { var f = picked.FirstOrDefault(y => y.id == x.id); return f != null ? f.to : x.path; }).ToList();
            var log = await BuildTo(cfg, srcs, outPath, "job_save", () =>
            {
                foreach (var f in picked)
                {
                    // 前の版の中身を覚えておく（プロジェクトに入っている版を見分けるため）
                    try { if (File.Exists(f.from) && !VersionStore.Has(f.id, f.from)) VersionStore.Remember(f.id, f.from); }
                    catch (Exception) { /* 覚えられなくても差し替えはできる */ }
                    if (!ZipUtil.IsRef(f.to)) continue;
                    int i = live.FindIndex(x => x.id == f.id);
                    try { srcs[i] = Norm(ZipUtil.Extract(f.to)); }
                    catch (Exception e) { throw new IOException(Txt.F("zip_fail", Path.GetFileName(ZipUtil.ZipOf(f.to)), e.Message), e); }
                }
            });
            if (log == null) return false;

            Action<BundlerConfig> replace = c =>
            {
                foreach (var f in picked)
                {
                    var s = c.sources.FirstOrDefault(x => x.id == f.id && SamePath(x.path, f.from));
                    if (s == null) continue;
                    s.path = srcs[live.FindIndex(x => x.id == f.id)];
                    s.origin = ZipUtil.IsRef(f.to) ? ZipUtil.ZipOf(f.to) : "";
                }
            };
            replace(cfg);
            Record(Signature(cfg), outPath, removed, replace);
            return true;
        }

        void Reload()
        {
            cfg = BundlerConfigStore.Load();
            if (sourcesBox != null) RefreshAll();
        }

        void StartScan()
        {
            var sources = cfg.sources.Where(x => !x.removed).Select(x => new[] { x.path, x.origin ?? "" }).ToList();
            var listed = Listed(cfg);
            var watch = cfg.watchFolder;
            var ids = cfg.sources.Where(x => !x.removed).Select(x => new KeyValuePair<string, string>(x.id, x.path)).ToList();

            System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    var quick = FindNewer(sources, listed, null, false);
                    lock (scanLock) scanResult = quick;
                    scanDone = 0; scanTotal = 0; scanFull = true;
                    var full = FindNewer(sources, listed, watch, true);
                    lock (scanLock) scanResult = full;
                }
                catch (Exception e) { Debug.LogWarning("[PackageBundler] " + Txt.F("upd_error", e.Message)); }
                finally
                {
                    scanFull = false;
                    lock (scanLock) scanning = false;
                }
                RememberVersions(ids);
            });
        }

        static int remembering;

        // 一覧にあるパッケージの中身を裏で覚えておく（読むのは新しいものだけ）
        static void RememberVersions(List<KeyValuePair<string, string>> ids)
        {
            if (System.Threading.Interlocked.Exchange(ref remembering, 1) != 0) return;
            try
            {
                foreach (var x in ids)
                    try { VersionStore.Remember(x.Key, x.Value); } catch (Exception) { }
            }
            finally { System.Threading.Interlocked.Exchange(ref remembering, 0); }
        }

        void PollScan()
        {
            UpdateScanOverlay();
            DrawJob();
            Dictionary<string, string> res;
            bool again;
            lock (scanLock)
            {
                again = rescan && !scanning;
                if (again) { rescan = false; scanning = true; }
                res = scanResult;
                scanResult = null;
            }
            if (again) StartScan();
            if (res == null || cfg == null) return;

            // 一覧から消えた行の結果は使わない
            var live = new HashSet<string>(cfg.sources.Where(x => !x.removed).Select(x => x.path));
            res = res.Where(kv => live.Contains(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value);
            bool same = res.Count == newer.Count && res.All(kv => { string v; return newer.TryGetValue(kv.Key, out v) && v == kv.Value; });
            if (same) return;
            newer.Clear();
            foreach (var kv in res) newer[kv.Key] = kv.Value;
            if (sourcesBox != null && dragFrom < 0) DrawSources();
        }

        /// <summary>更新版を探している間、パッケージの欄に半透明の白い幕と進み具合を出す</summary>
        void UpdateScanOverlay()
        {
            if (scanOverlay == null) return;
            bool busy;
            lock (scanLock) busy = scanning && scanFull;
            if (busy && (cfg == null || cfg.sources.All(x => x.removed))) busy = false;
            // 白い幕を出すのは、その場所を初めて調べるときだけ。2 回目からは画面を隠さず裏で調べる（点滅して見えるため）
            string place = cfg != null ? cfg.watchFolder ?? "" : "";
            if (busy && place == SessionState.GetString(ScannedKey, "\n")) busy = false;
            if (!busy && scanShownSince >= 0 && scannedPlace == place) SessionState.SetString(ScannedKey, place);
            if (busy) scannedPlace = place;
            double now = EditorApplication.timeSinceStartup;
            if (!busy) scanShownSince = -1;
            else if (scanShownSince < 0) scanShownSince = now;
            // すぐ終わるときはちらつかないように出さない
            bool show = busy && now - scanShownSince > 0.4;
            var want = show ? DisplayStyle.Flex : DisplayStyle.None;
            scanOverlay.style.display = want;
            if (!show) return;
            scanOverlay.BringToFront();
            int total = scanTotal, done = scanDone;
            float f = total > 0 ? Mathf.Clamp01((float)done / total) : 0f;
            scanFill.style.width = Length.Percent(f * 100f);
            scanPercent.text = total > 0 ? Mathf.RoundToInt(f * 100f) + "%" : "";
        }

        static Dictionary<string, string> FindNewer(List<string[]> sources, HashSet<string> listed, string watch, bool report)
        {
            var result = new Dictionary<string, string>();
            var cache = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

            // 「更新版を探す場所」は先にまとめて一覧にする（フォルダごとに進み具合を出す）
            if (!string.IsNullOrEmpty(watch) && sources.Count > 0)
            {
                string wkey = watch + "|" + WatchDepth;
                if (report) { scanDone = 0; scanTotal = sources.Count; }
                var wfiles = WatchFiles(watch, tops => { if (report) scanTotal = tops + sources.Count; }, () => { if (report) scanDone++; });
                cache[wkey] = wfiles;
            }

            foreach (var src in sources)
            {
                string path = src[0], origin = src[1];
                var stem = VersionUtil.Stem(path);
                if (stem.Length < 2) { if (report) scanDone++; continue; }

                var dirs = new List<KeyValuePair<string, int>>();
                var own = SafeDir(string.IsNullOrEmpty(origin) ? path : origin);
                if (!string.IsNullOrEmpty(own)) dirs.Add(new KeyValuePair<string, int>(own, 0));
                // 元のファイルの 2 つ上のフォルダ（例: ショップ番号/商品_v1/商品_v1/x.unitypackage → ショップ番号）
                var up = UpDir(own, 2);
                if (!string.IsNullOrEmpty(origin) && up != null) dirs.Add(new KeyValuePair<string, int>(up, 2));
                if (!string.IsNullOrEmpty(watch)) dirs.Add(new KeyValuePair<string, int>(watch, WatchDepth));

                var cands = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var d in dirs)
                {
                    string key = d.Key + "|" + d.Value;
                    List<string> files;
                    if (!cache.TryGetValue(key, out files))
                    {
                        files = new List<string>();
                        ListPackages(d.Key, d.Value, files);
                        cache[key] = files;
                    }
                    foreach (var f in files)
                    {
                        try
                        {
                        if (listed.Contains(Norm(f))) continue;
                        if (!string.IsNullOrEmpty(origin) && ZipUtil.IsRef(f) && SamePath(ZipUtil.ZipOf(f), origin)) continue;
                        if (VersionUtil.Stem(f) != stem) continue;
                        if (!VersionUtil.IsNewer(f, path)) continue;
                        cands.Add(f);
                        }
                        catch (Exception) { /* 名前が読めないファイルなどは飛ばす */ }
                    }
                }
                var best = OriginIndex.PickUpdate(path,
                    cands.OrderBy(x => x, Comparer<string>.Create((x, y) => VersionUtil.IsNewer(x, y) ? -1 : VersionUtil.IsNewer(y, x) ? 1 : 0)).ToList(),
                    sources.Select(x => x[0]));
                if (best != null) result[path] = Norm(best);
                if (report) scanDone++;
            }
            return result;
        }

        /// <summary>「更新版を探す場所」にあるパッケージの一覧（少しの間覚えておく）</summary>
        static List<string> WatchFiles(string watch, Action<int> begin, Action step)
        {
            string key = watch + "|" + WatchDepth;
            lock (watchCacheLock)
                if (watchCache != null && watchCacheKey == key && (DateTime.UtcNow - watchCacheTime).TotalSeconds < WatchCacheSeconds)
                    return watchCache;
            var files = new List<string>();
            string[] tops;
            try { tops = Directory.Exists(watch) ? Directory.GetDirectories(watch) : new string[0]; }
            catch (Exception) { tops = new string[0]; }
            if (begin != null) begin(tops.Length);
            ListPackages(watch, 0, files);
            foreach (var t in tops)
            {
                ListPackages(t, WatchDepth - 1, files);
                if (step != null) step();
            }
            lock (watchCacheLock) { watchCache = files; watchCacheKey = key; watchCacheTime = DateTime.UtcNow; }
            return files;
        }

        /// <summary>同じパッケージのほかの版がありそうな場所（更新版を探すときと同じ範囲）にあるパッケージ</summary>
        internal static List<string> NearbyPackages(BundlerSource src, string watch)
        {
            var files = new List<string>();
            var own = SafeDir(string.IsNullOrEmpty(src.origin) ? src.path : src.origin);
            if (!string.IsNullOrEmpty(own)) ListPackages(own, 0, files);
            var up = UpDir(own, 2);
            if (!string.IsNullOrEmpty(src.origin) && up != null) ListPackages(up, 2, files);
            if (!string.IsNullOrEmpty(watch)) files.AddRange(WatchFiles(watch, null, null));
            return files;
        }

        /// <summary>更新版を探す場所の深さ（「このプロジェクトから追加」で元のファイルを探す深さと同じ）</summary>
        const int WatchDepth = 4;

        /// <summary>n 個上のフォルダ。ドライブの直下より上には行かない</summary>
        static string UpDir(string dir, int n)
        {
            try
            {
                if (string.IsNullOrEmpty(dir)) return null;
                var d = new DirectoryInfo(dir);
                for (int i = 0; i < n && d != null; i++) d = d.Parent;
                if (d == null || d.Parent == null) return null;   // ドライブ直下そのものは広すぎるので探さない
                return d.FullName;
            }
            catch (Exception) { return null; }
        }

        internal static void ListPackages(string dir, int depth, List<string> result)
        {
            try
            {
                if (!Directory.Exists(dir)) return;
                result.AddRange(Directory.GetFiles(dir, "*.unitypackage", SearchOption.TopDirectoryOnly));
                foreach (var zip in Directory.GetFiles(dir, "*.zip", SearchOption.TopDirectoryOnly))
                {
                    try { result.AddRange(ZipUtil.ListPackages(zip)); }
                    catch (Exception) { /* 壊れた zip などは無視 */ }
                }
                if (depth > 0)
                    foreach (var sub in Directory.GetDirectories(dir))
                        ListPackages(sub, depth - 1, result);
            }
            catch (Exception) { /* アクセスできないフォルダは無視 */ }
        }

        // -------------------------------------------------------------- ユーティリティ
        static string PickPackage(string current)
        {
            var dir = string.IsNullOrEmpty(current) ? "" : (SafeDir(current) ?? "");
            var p = EditorUtility.OpenFilePanelWithFilters(Txt.Tr("pick_package"), dir,
                new[] { "Unity Package / zip", "unitypackage,zip" });
            return string.IsNullOrEmpty(p) ? null : Norm(p);
        }

        /// <summary>画面表示用のパス。UI Toolkit は "\r" などを制御文字として解釈してしまうので / に置き換える</summary>
        static string Disp(string p)
        {
            return string.IsNullOrEmpty(p) ? "" : p.Replace('\\', '/');
        }

        static string Norm(string p)
        {
            if (string.IsNullOrEmpty(p)) return "";
            if (ZipUtil.IsRef(p)) return p;   // zip の中を指す文字列はそのまま
            try { return Path.GetFullPath(p); } catch { return p; }
        }

        static bool SamePath(string a, string b)
        {
            return string.Equals(Norm(a), Norm(b), StringComparison.OrdinalIgnoreCase);
        }

        static string SafeDir(string p)
        {
            try { return string.IsNullOrEmpty(p) ? null : Path.GetDirectoryName(p); } catch { return null; }
        }
    }
}
