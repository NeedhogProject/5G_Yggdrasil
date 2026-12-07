/*
 * PlayerAnimRefresher.cs
 * 메뉴 Yggdrasil/플레이어 새 걷기, 달리기 적용 (12.07)
 * Walk.fbx, Run.fbx 파일 내용을 새 동작으로 바꾼 뒤 실행한다 (파일 이름과 연결은 그대로라 컨트롤러는 손댈 필요 없음)
 *  - 예전 동작 길이로 잘려 있는 동작 구간(시작, 끝 프레임)을 새 파일 길이에 맞춘다
 *  - 반복, 휴머노이드 설정 등 나머지 설정은 그대로 둔다
 * 담당: 김보민
 */

using UnityEditor;
using UnityEngine;

public static class PlayerAnimRefresher
{
    private const string DIR = "Assets/Art/ModelingRigging/Animation/Player/";
    private static readonly string[] FILES = { "Walk.fbx", "Run.fbx" };

    [MenuItem("Yggdrasil/플레이어 새 걷기, 달리기 적용 (12.07)")]
    private static void Refresh()
    {
        string msg = "[플레이어동작]";
        for (int i = 0; i < FILES.Length; i++)
        {
            string path = DIR + FILES[i];
            ModelImporter imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null)
            {
                msg += "\n- 없음: " + path;
                continue;
            }
            ModelImporterClipAnimation[] defaults = imp.defaultClipAnimations;
            ModelImporterClipAnimation[] clips = imp.clipAnimations;
            if (defaults == null || defaults.Length == 0)
            {
                msg += "\n- 동작 없음: " + FILES[i];
                continue;
            }
            if (clips == null || clips.Length == 0)
            {
                clips = defaults;
            }
            for (int c = 0; c < clips.Length; c++)
            {
                ModelImporterClipAnimation src = FindTake(defaults, clips[c].takeName);
                clips[c].firstFrame = src.firstFrame;
                clips[c].lastFrame = src.lastFrame;
                msg += "\n- " + FILES[i] + " " + clips[c].name + ": " + src.firstFrame + " ~ " + src.lastFrame + " 프레임";
            }
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
        }
        Debug.Log(msg + "\n플레이로 걷기, 달리기 확인");
    }

    // 같은 이름의 원본 동작 (없으면 첫 번째)
    private static ModelImporterClipAnimation FindTake(ModelImporterClipAnimation[] defaults, string take)
    {
        for (int i = 0; i < defaults.Length; i++)
        {
            if (defaults[i].takeName == take)
            {
                return defaults[i];
            }
        }
        return defaults[0];
    }
}
