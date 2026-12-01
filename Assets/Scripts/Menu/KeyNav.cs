// 키보드만으로 메뉴 조작: 이 컴포넌트를 창(또는 버튼 묶음)에 붙이면
//   - 켜질 때 첫 버튼을 골라 둔다 (선택된 버튼은 마우스를 올린 것처럼 밝아짐)
//   - 위/아래(방향키·W/S)로 줄 이동, 같은 줄의 버튼은 왼쪽/오른쪽, 음량 바는 왼쪽/오른쪽으로 크기 조절
//   - Space / Enter 로 누르기 (Unity EventSystem 의 Submit)
//   - 창이 여러 개 겹치면 가장 나중에 켜진 창만 움직인다. 창이 닫히면 아래 창으로 돌아감
//   - 마우스를 올리면 그 버튼이 선택된다 (키보드와 마우스 표시가 따로 놀지 않게)
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Specimen07
{
    public class KeyNav : MonoBehaviour
    {
        static readonly List<KeyNav> stack = new List<KeyNav>();
        public static KeyNav Top { get { return stack.Count > 0 ? stack[stack.Count - 1] : null; } }

        public Selectable first;          // 켜질 때 고를 버튼 (비우면 맨 위 왼쪽)
        List<Selectable> items = new List<Selectable>();
        int dirtyFrame = -1;

        void OnEnable()
        {
            stack.Remove(this); stack.Add(this);
            Refresh();
        }

        void OnDisable()
        {
            stack.Remove(this);
            var es = EventSystem.current;
            if (es != null && es.currentSelectedGameObject != null && es.currentSelectedGameObject.transform.IsChildOf(transform))
                es.SetSelectedGameObject(null);
            if (Top != null) Top.Refresh();
        }

        // 버튼이 바뀌었을 때 (다음 프레임에 다시 묶음)
        public void Refresh() { dirtyFrame = Time.frameCount; }

        void LateUpdate()
        {
            if (Top != this) return;
            var es = EventSystem.current;
            if (es == null) return;
            if (dirtyFrame >= 0 && Time.frameCount > dirtyFrame) { dirtyFrame = -1; Rebuild(); SelectFirst(); return; }
            var cur = es.currentSelectedGameObject;
            if (cur == null || !cur.activeInHierarchy || !cur.transform.IsChildOf(transform) || !IsUsable(cur.GetComponent<Selectable>()))
            {
                if (dirtyFrame < 0) { Rebuild(); SelectFirst(); }
            }
        }

        static bool IsUsable(Selectable s) { return s != null && s.isActiveAndEnabled && s.interactable; }

        // 가장 가까운 KeyNav 가 나인 것만 (안쪽 창의 버튼은 그 창이 맡음)
        bool Mine(Component c)
        {
            for (var t = c.transform; t != null; t = t.parent)
            {
                var k = t.GetComponent<KeyNav>();
                if (k != null) return k == this;
            }
            return false;
        }

        void Rebuild()
        {
            items = GetComponentsInChildren<Selectable>(false).Where(s => IsUsable(s) && Mine(s)).ToList();
            // 줄 나누기: 화면 높이가 비슷한 것끼리 (위 → 아래, 왼쪽 → 오른쪽)
            var rows = new List<List<Selectable>>();
            foreach (var s in items.OrderByDescending(s => Center(s).y))
            {
                var row = rows.LastOrDefault();
                if (row != null && Mathf.Abs(Center(row[0]).y - Center(s).y) < 24) row.Add(s);
                else rows.Add(new List<Selectable> { s });
            }
            foreach (var r in rows) r.Sort((a, b) => Center(a).x.CompareTo(Center(b).x));
            items = rows.SelectMany(r => r).ToList();
            for (int ri = 0; ri < rows.Count; ri++)
            {
                var up = rows[(ri - 1 + rows.Count) % rows.Count];
                var down = rows[(ri + 1) % rows.Count];
                for (int ci = 0; ci < rows[ri].Count; ci++)
                {
                    var s = rows[ri][ci];
                    var nav = new Navigation { mode = Navigation.Mode.Explicit };
                    nav.selectOnUp = rows.Count > 1 ? Nearest(up, Center(s).x) : null;
                    nav.selectOnDown = rows.Count > 1 ? Nearest(down, Center(s).x) : null;
                    if (!(s is Slider))   // 바는 왼쪽/오른쪽으로 값을 바꾼다
                    {
                        nav.selectOnLeft = ci > 0 ? rows[ri][ci - 1] : null;
                        nav.selectOnRight = ci < rows[ri].Count - 1 ? rows[ri][ci + 1] : null;
                    }
                    s.navigation = nav;
                    if (s.GetComponent<HoverSelect>() == null) s.gameObject.AddComponent<HoverSelect>();
                }
            }
        }

        static Vector2 Center(Selectable s)
        {
            var rt = s.transform as RectTransform;
            if (rt == null) return s.transform.position;
            var c = new Vector3[4]; rt.GetWorldCorners(c);
            return (c[0] + c[2]) * 0.5f;
        }

        static Selectable Nearest(List<Selectable> row, float x)
        {
            Selectable best = null; float bd = float.MaxValue;
            foreach (var s in row) { float d = Mathf.Abs(Center(s).x - x); if (d < bd) { bd = d; best = s; } }
            return best;
        }

        void SelectFirst()
        {
            var es = EventSystem.current;
            if (es == null) return;
            var pick = IsUsable(first) && Mine(first) ? first : items.FirstOrDefault();
            es.SetSelectedGameObject(pick != null ? pick.gameObject : null);
        }

        // 이 창에서 처음 고를 버튼을 바꾸고 바로 선택
        public void Select(Selectable s)
        {
            first = s;
            var es = EventSystem.current;
            if (es != null && IsUsable(s)) es.SetSelectedGameObject(s.gameObject);
        }
    }

    // 마우스를 올리면 그 버튼을 선택 상태로 (키보드 선택 표시와 하나로)
    public class HoverSelect : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
    {
        const float SEL_SCALE = 1.06f;   // 선택된 버튼은 살짝 커진다 (색은 버튼의 selectedColor)

        public void OnPointerEnter(PointerEventData e)
        {
            var s = GetComponent<Selectable>();
            if (s != null && s.interactable && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        }

        bool Skip { get { return GetComponent<SimpleMenuButton>() != null || GetComponent<Slider>() != null; } }   // 메인 메뉴 띠 버튼은 스스로 늘어남
        public void OnSelect(BaseEventData e) { if (!Skip) transform.localScale = Vector3.one * SEL_SCALE; }
        public void OnDeselect(BaseEventData e) { transform.localScale = Vector3.one; }
        void OnDisable() { transform.localScale = Vector3.one; }
    }
}
