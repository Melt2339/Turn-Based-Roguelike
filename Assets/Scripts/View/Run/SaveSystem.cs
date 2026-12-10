using System;
using System.IO;
using TBR.Logic.Run;
using UnityEngine;

namespace TBR.View.Run
{
    /// <summary>
    /// 판 저장 파일과 플레이 기록을 다룬다. 위치: Application.persistentDataPath
    ///   save_run.json  : 진행 중인 판 하나 (칸이 바뀔 때마다 덮어씀, 판이 끝나면 지움)
    ///   playlog.jsonl  : 끝난 판마다 한 줄씩 추가 (밸런스 조정용)
    /// </summary>
    public static class SaveSystem
    {
        private const string SaveFileName = "save_run.json";
        private const string LogFileName = "playlog.jsonl";

        public static string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);
        public static string LogPath => Path.Combine(Application.persistentDataPath, LogFileName);

        private static bool pathLogged;

        public static void Save(RunSaveData data)
        {
            try
            {
                // 저장 도중 꺼져도 기존 파일이 깨지지 않게: 임시 파일에 먼저 쓰고 바꿔치기
                string tempPath = SavePath + ".tmp";
                File.WriteAllText(tempPath, JsonUtility.ToJson(data, true));
                if (File.Exists(SavePath))
                    File.Replace(tempPath, SavePath, null);
                else
                    File.Move(tempPath, SavePath);

                if (!pathLogged)
                {
                    pathLogged = true;
                    Debug.Log($"[SaveSystem] 저장 위치: {SavePath}");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] 저장 실패: {e.Message}");
            }
        }

        /// <summary>저장 파일이 있고 읽을 수 있으면 true.</summary>
        public static bool TryLoad(out RunSaveData data)
        {
            data = null;
            if (!File.Exists(SavePath))
                return false;

            try
            {
                data = JsonUtility.FromJson<RunSaveData>(File.ReadAllText(SavePath));
                return data != null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] 저장 파일을 읽지 못했습니다 ({e.Message}). 새 판으로 시작합니다.");
                return false;
            }
        }

        public static void Delete()
        {
            try
            {
                if (File.Exists(SavePath))
                    File.Delete(SavePath);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] 저장 삭제 실패: {e.Message}");
            }
        }

        public static void AppendLog(RunLogEntry entry)
        {
            try
            {
                File.AppendAllText(LogPath, JsonUtility.ToJson(entry) + "\n");
                Debug.Log($"[SaveSystem] 플레이 기록 추가: {LogPath}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] 플레이 기록 실패: {e.Message}");
            }
        }
    }
}
