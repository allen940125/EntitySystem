using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace YourName.GitTool
{
    public class GitWindow : EditorWindow
    {
        // 用來存放你在 Project 視窗選取的目標資料夾
        private DefaultAsset targetFolder;
        private string commitMessage = "Update files";
        private string outputLog = "請先在上方拖入 Assets 裡的目標子資料夾...";

        [MenuItem("Tools/My Git Tool")]
        public static void ShowWindow()
        {
            GetWindow<GitWindow>("Git Tool");
        }

        private void OnGUI()
        {
            GUILayout.Label("1. 指定要單獨管理的資料夾：", EditorStyles.boldLabel);
            
            // 讓你直接從 Project 視窗拖曳資料夾進來，或點右邊圓圈選取
            targetFolder = (DefaultAsset)EditorGUILayout.ObjectField(
                "目標資料夾", 
                targetFolder, 
                typeof(DefaultAsset), 
                false
            );

            string fullTargetPath = GetTargetFullPath();

            if (string.IsNullOrEmpty(fullTargetPath))
            {
                EditorGUILayout.HelpBox("請從 Project 視窗拖入一個「資料夾」（例如 Assets/MyTool）。", MessageType.Warning);
                return; // 還沒選資料夾前，先鎖住下面的按鈕避免誤操作整個專案
            }

            EditorGUILayout.HelpBox($"目前鎖定路徑（只會操作此資料夾）：\n{fullTargetPath}", MessageType.Info);

            GUILayout.Space(10);
            GUILayout.Label("2. Git 操作：", EditorStyles.boldLabel);

            if (GUILayout.Button("初始化獨立倉庫 (git init)", GUILayout.Height(25)))
            {
                outputLog = RunGitCommand("init", fullTargetPath);
            }

            if (GUILayout.Button("檢查狀態 (git status)", GUILayout.Height(25)))
            {
                outputLog = RunGitCommand("status", fullTargetPath);
            }

            GUILayout.Space(5);
            commitMessage = EditorGUILayout.TextField("Commit 訊息", commitMessage);

            if (GUILayout.Button("暫存並提交 (git add . & commit)", GUILayout.Height(30)))
            {
                string addOut = RunGitCommand("add .", fullTargetPath);
                string commitOut = RunGitCommand($"commit -m \"{commitMessage}\"", fullTargetPath);
                outputLog = $"{addOut}\n{commitOut}";
            }

            if (GUILayout.Button("推送到遠端 (git push)", GUILayout.Height(30)))
            {
                outputLog = RunGitCommand("push", fullTargetPath);
            }

            GUILayout.Space(10);
            GUILayout.Label("執行結果：", EditorStyles.boldLabel);
            EditorGUILayout.TextArea(outputLog, GUILayout.ExpandHeight(true));
        }

        // 將 Unity 的 "Assets/XXX" 轉換成電腦的絕對路徑 "D:/.../Assets/XXX"
        private string GetTargetFullPath()
        {
            if (targetFolder == null) return null;

            string assetPath = AssetDatabase.GetAssetPath(targetFolder);
            
            // 確認選到的是「資料夾」而不是單一檔案
            if (!AssetDatabase.IsValidFolder(assetPath)) return null;

            // Application.dataPath 是 ".../Assets"，所以去掉開頭的 "Assets" 再接起來
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.GetFullPath(Path.Combine(projectRoot, assetPath));
        }

        private string RunGitCommand(string arguments, string workingDirectory)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = "git",
                Arguments = arguments,
                WorkingDirectory = workingDirectory, // 關鍵：只對你指定的那個子資料夾執行 Git
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8,
                StandardErrorEncoding = System.Text.Encoding.UTF8
            };

            try
            {
                using (Process process = Process.Start(startInfo))
                {
                    string output = process.StandardOutput.ReadToEnd();
                    string error = process.StandardError.ReadToEnd();
                    process.WaitForExit();

                    if (!string.IsNullOrEmpty(error))
                    {
                        return string.IsNullOrEmpty(output) ? error : output + "\n" + error;
                    }
                    return string.IsNullOrEmpty(output) ? "指令執行完成（無回傳訊息）" : output;
                }
            }
            catch (System.Exception e)
            {
                return $"執行失敗：\n{e.Message}";
            }
        }
    }
}