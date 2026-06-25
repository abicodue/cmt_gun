using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class ColliderMerger : EditorWindow
{
    [MenuItem("Tools/Geon/선택한 BoxCollider 하나로 합치기")]
    public static void MergeColliders()
    {
        // 1. 선택된 오브젝트 가져오기
        GameObject[] selectedObjects = Selection.gameObjects;
        if (selectedObjects.Length == 0)
        {
            EditorUtility.DisplayDialog("알림", "하이어라키에서 병합할 벽(오브젝트)들을 여러 개 선택해주세요.", "확인");
            return;
        }

        // 2. 선택된 오브젝트들의 모든 BoxCollider 수집
        List<BoxCollider> colliders = new List<BoxCollider>();
        foreach (GameObject go in selectedObjects)
        {
            BoxCollider[] cols = go.GetComponentsInChildren<BoxCollider>();
            colliders.AddRange(cols);
        }

        if (colliders.Count == 0)
        {
            EditorUtility.DisplayDialog("알림", "선택된 오브젝트들에 BoxCollider가 없습니다.", "확인");
            return;
        }

        // 3. 전체 바운딩 박스(크기) 계산
        Bounds combinedBounds = colliders[0].bounds;
        for (int i = 1; i < colliders.Count; i++)
        {
            combinedBounds.Encapsulate(colliders[i].bounds);
        }

        // 4. 새로운 통합 콜라이더 오브젝트 생성
        GameObject mergedObj = new GameObject("Merged_Wall_Collider");
        
        // Ctrl+Z (실행 취소)를 위한 등록
        Undo.RegisterCreatedObjectUndo(mergedObj, "Merge Colliders");

        // 하이어라키 정리를 위해 첫 번째 선택된 오브젝트의 부모와 동일하게 설정
        if (selectedObjects[0].transform.parent != null)
        {
            mergedObj.transform.SetParent(selectedObjects[0].transform.parent);
        }

        // 중앙 위치 지정
        mergedObj.transform.position = combinedBounds.center;
        mergedObj.transform.rotation = Quaternion.identity;
        mergedObj.transform.localScale = Vector3.one;

        // 통합 BoxCollider 추가 및 크기 세팅
        BoxCollider newCollider = mergedObj.AddComponent<BoxCollider>();
        newCollider.center = Vector3.zero;
        newCollider.size = combinedBounds.size;

        // 5. 기존의 자잘한 콜라이더들 일괄 삭제 (메쉬나 렌더러는 냅둠)
        int removedCount = 0;
        foreach (BoxCollider col in colliders)
        {
            Undo.DestroyObjectImmediate(col);
            removedCount++;
        }

        // 6. 새로 만든 통합 콜라이더를 에디터 상에서 바로 선택해주기
        Selection.activeGameObject = mergedObj;

        Debug.Log($"[Geon Tool] {removedCount}개의 자잘한 콜라이더를 1개의 통짜 콜라이더로 병합 완료!");
    }
}
