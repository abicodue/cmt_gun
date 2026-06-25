using UnityEngine;
using UnityEditor;

public class DungeonColliderFixer
{
    // 상단 메뉴바에 Tools -> 던전 콜라이더 자동 수정 버튼 생성
    [MenuItem("Tools/던전 콜라이더 자동 수정")]
    public static void FixColliders()
    {
        // 현재 하이어라키에서 선택된 오브젝트를 가져옵니다.
        GameObject target = Selection.activeGameObject;
        if (target == null)
        {
            EditorUtility.DisplayDialog("알림", "수정할 던전 최상위 오브젝트를 하이어라키에서 선택해주세요!", "확인");
            return;
        }

        // 작업 취소(Ctrl+Z)가 가능하도록 등록
        Undo.RegisterFullObjectHierarchyUndo(target, "Fix Dungeon Colliders");

        int removedCount = 0;
        int addedCount = 0;

        // 1. 기존의 불필요한 원시 콜라이더들(Box, Sphere, Capsule) 일괄 제거
        Collider[] allColliders = target.GetComponentsInChildren<Collider>(true);
        foreach (Collider col in allColliders)
        {
            // MeshCollider는 놔두고, 방해되는 Box/Sphere/Capsule만 지웁니다.
            if (col is BoxCollider || col is SphereCollider || col is CapsuleCollider)
            {
                Undo.DestroyObjectImmediate(col);
                removedCount++;
            }
        }

        // 2. 실제 눈에 보이는 메쉬(MeshFilter)가 있는 모든 오브젝트에 MeshCollider 부착
        MeshFilter[] meshFilters = target.GetComponentsInChildren<MeshFilter>(true);
        foreach (MeshFilter mf in meshFilters)
        {
            // 이미 MeshCollider가 있다면 건너뜀
            if (mf.gameObject.GetComponent<MeshCollider>() == null)
            {
                Undo.AddComponent<MeshCollider>(mf.gameObject);
                addedCount++;
            }
        }

        // 작업 완료 알림
        EditorUtility.DisplayDialog("콜라이더 자동 수정 완료!", 
            $"던전 맵의 콜라이더 랩핑이 완벽하게 끝났습니다!\n\n삭제된 불량 콜라이더: {removedCount}개\n새로 부착된 정밀 콜라이더: {addedCount}개", 
            "확인");
    }
}
