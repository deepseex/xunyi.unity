using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Xunyi.Audio;

namespace Xunyi.Level
{
    /// <summary>
    /// 沿节点行走的角色控制器（第一关重构版）。
    /// 1) 以节点 Transform 为实时目标行走（可跟随摆渡船/浮石等移动节点）；
    /// 2) 胶囊贴地：每帧向下 CapsuleCast 取真实踏面高度，脚底永不陷入坡面/台阶凸角；
    /// 3) 净空探针：运行时创建忽略射线的 Capsule 碰撞体，提供 IsClear 给总控做头部净空判定，
    ///    并对侧向侵入做最小位移推出，保证任何时刻角色体积不与场景几何相交。
    /// </summary>
    public sealed class CharacterWalker : MonoBehaviour
    {
        [SerializeField, Range(0.5f, 30f)] private float _speed = 15f;
        [SerializeField, Range(90f, 1080f)] private float _turnSpeed = 640f;
        [Tooltip("物理安全网（贴地/侧向推挤）。关闭后角色完全按节点走，绝不会被碰撞卡住")]
        [SerializeField] private bool _physicsSafety = false;
        [SerializeField, Range(0f, 0.4f)] private float _bobHeight = 0.08f;
        [SerializeField, Range(2f, 20f)] private float _bobFrequency = 11f;

        [Header("碰撞体积（由构建器按模型包围盒自动填写）")]
        [SerializeField] private float _bodyRadius = 0.8f;
        [SerializeField] private float _bodyHeight = 3.5f;
        [SerializeField] private float _footRadius = 0.45f;
        [SerializeField] private float _clearanceMargin = 0.10f;
        [Tooltip("净空检测跳过脚底的高度（陡坡上球底不误触脚下坡面）")]
        [SerializeField] private float _footSkip = 0.45f;

        private const int ProbeLayer = 2;   // Ignore Raycast：不拦截机关点选射线
        private Coroutine _routine;
        private Coroutine _feedbackRoutine;
        private Transform _visualRoot;
        private Vector3 _visualBaseLocalPos;
        private Quaternion _visualBaseLocalRot = Quaternion.identity;
        private CapsuleCollider _probe;
        private Collider[] _overlapBuffer = new Collider[32];
        private float _stepAccum;
        private float _stuckTime;

        public bool IsWalking => _routine != null;
        public float BodyHeight => _bodyHeight;

        private Vector3 _lastFacingPos;

        private void Awake()
        {
            CacheVisualRoot();
            EnsureProbe();
            _lastFacingPos = transform.position;
        }

        /// <summary>
        /// 每帧按实际位移方向转身：不依赖行走协程的节点朝向，
        /// 因此旋转桥载人、竖直爬升、被推挤等情况下也始终面朝前进方向。
        /// </summary>
        private void LateUpdate()
        {
            Vector3 delta = transform.position - _lastFacingPos;
            _lastFacingPos = transform.position;
            delta.y = 0f;
            if (delta.sqrMagnitude < 0.00002f) return;

            Quaternion look = Quaternion.LookRotation(delta.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, _turnSpeed * Time.deltaTime);
        }

        private void CacheVisualRoot()
        {
            Transform found = transform.Find("Visual");
            _visualRoot = found != null ? found : null;
            if (_visualRoot != null)
            {
                _visualBaseLocalPos = _visualRoot.localPosition;
                _visualBaseLocalRot = _visualRoot.localRotation;
            }
        }

        /// <summary>创建（或按参数重建）角色碰撞探针；编辑器构建期也可调用以做物理校验。</summary>
        public void EnsureProbe()
        {
            if (_bodyRadius <= 0.01f || _bodyHeight <= 0.1f) return;
            float r = _bodyRadius + _clearanceMargin;
            // 胶囊从脚底上方 _footSkip 起，到身高 + 余量为止（不重复叠加脚底偏移）
            float h = Mathf.Max(_bodyHeight + 0.10f - _footSkip, 2f * r + 0.05f);

            if (_probe == null)
            {
                Transform existing = transform.Find("BodyProbe");
                GameObject go = existing != null ? existing.gameObject : new GameObject("BodyProbe");
                go.layer = ProbeLayer;
                go.transform.SetParent(transform, false);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                _probe = go.AddComponent<CapsuleCollider>();
                _probe.isTrigger = false;
            }
            _probe.center = new Vector3(0f, _footSkip + h * 0.5f, 0f);
            _probe.radius = r;
            _probe.height = h;
            _probe.direction = 1;
        }

        private Vector3 CapsuleCenter(Vector3 feet)
        {
            float h = _probe != null ? _probe.height : _bodyHeight;
            return new Vector3(feet.x, feet.y + _footSkip + h * 0.5f, feet.z);
        }

        public void ConfigureBody(float radius, float height, float footRadius)
        {
            _bodyRadius = radius;
            _bodyHeight = height;
            _footRadius = footRadius;
            EnsureProbe();
        }

        public void Stop()
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
            }
            ResetVisualPose();
        }

        public void Walk(IList<Transform> nodes, Action onComplete)
        {
            Stop();
            StopFeedback();
            if (nodes == null || nodes.Count == 0)
            {
                onComplete?.Invoke();
                return;
            }
            _routine = StartCoroutine(WalkRoutine(nodes, onComplete));
        }

        public void PlayBlockedFeedback()
        {
            if (IsWalking) return;
            StopFeedback();
            _feedbackRoutine = StartCoroutine(BlockedRoutine());
        }

        public void PlayVictoryCelebration()
        {
            StopFeedback();
            _feedbackRoutine = StartCoroutine(VictoryRoutine());
        }

        private void StopFeedback()
        {
            if (_feedbackRoutine == null) return;
            StopCoroutine(_feedbackRoutine);
            _feedbackRoutine = null;
            ResetVisualPose();
        }

        /// <summary>头顶/身周净空检测：从脚底上方 _footSkip 起的胶囊体是否与任何场景碰撞体相交。</summary>
        public bool IsClear(Vector3 feetPos, out Collider blocker)
        {
            return CheckCapsule(feetPos, out blocker);
        }

        private bool CheckCapsule(Vector3 feetPos, out Collider blocker)
        {
            blocker = null;
            if (_probe == null) return true;
            float r = _probe.radius;
            float h = _probe.height;
            Vector3 c = CapsuleCenter(feetPos);
            Vector3 p1 = new Vector3(c.x, c.y - h * 0.5f + r, c.z);
            Vector3 p2 = new Vector3(c.x, c.y + h * 0.5f - r, c.z);
            if (p2.y < p1.y) p2.y = p1.y;

            int count = Physics.OverlapCapsuleNonAlloc(p1, p2, r, _overlapBuffer, ~0, QueryTriggerInteraction.Ignore);
            if (count > _overlapBuffer.Length) count = _overlapBuffer.Length;

            for (int i = 0; i < count; i++)
            {
                Collider col = _overlapBuffer[i];
                if (col == null || col == _probe) continue;
                if (Physics.ComputePenetration(_probe, c, Quaternion.identity,
                        col, col.transform.position, col.transform.rotation, out _, out float dist) && dist > 0.001f)
                {
                    blocker = col;
                    return false;
                }
            }
            return true;
        }

        private bool TryGround(Vector3 pos, out float groundY)
        {
            groundY = 0f;
            float r = _footRadius;
            float lift = 0.30f;
            Vector3 p1 = new Vector3(pos.x, pos.y + lift + r, pos.z);
            Vector3 p2 = new Vector3(pos.x, pos.y + lift + Mathf.Max(0.2f, _bodyHeight * 0.3f), pos.z);
            if (Physics.CapsuleCast(p1, p2, r, Vector3.down, out RaycastHit hit, lift + 0.60f, ~0, QueryTriggerInteraction.Ignore))
            {
                groundY = pos.y + lift - hit.distance;
                return true;
            }
            return false;
        }

        private float _ignorePushTimer;

        private void ResolveSidePenetration()
        {
            if (_probe == null) return;
            if (_ignorePushTimer > 0f) return;
            if (CheckCapsule(transform.position, out Collider c)) return;

            Vector3 center = CapsuleCenter(transform.position);
            if (c != null && Physics.ComputePenetration(_probe, center, Quaternion.identity,
                    c, c.transform.position, c.transform.rotation, out Vector3 dir, out float dist))
            {
                // 只处理「侧向」穿插：法线朝下/朝上都是与踏面的正常接触，横向推会来回抖
                if (dir.y < -0.35f || dir.y > 0.75f) return;

                // 低矮障碍（顶面在脚面上方 0.45 内）视为台阶：直接踏上去，绝不用横向推，
                // 否则低帧率下单帧位移大，角色会在桥沿反复被推回 → 表现为「上桥卡住」
                if (c.bounds.max.y <= transform.position.y + 0.45f) return;

                Vector3 push = dir * dist;
                push.y = 0f;
                float m = push.magnitude;
                // 小穿透忽略（否则贴面行走会持续抖）；大穿透必须全额推开，限幅会把角色「顶」在原地
                if (m < 0.05f) return;
                transform.position += push;
            }
        }

        private IEnumerator WalkRoutine(IList<Transform> nodes, Action onComplete)
        {
            float bobPhase = 0f;
            _stepAccum = 0f;

            for (int i = 0; i < nodes.Count; i++)
            {
                Transform node = nodes[i];
                if (node == null) continue;
                Vector3 target = node.position;

                while ((transform.position - target).sqrMagnitude > 0.0016f)
                {
                    if (node != null) target = node.position;   // 实时目标：跟随移动节点
                    Vector3 prevPos = transform.position;
                    Vector3 to = target - prevPos;
                    Vector3 flat = new Vector3(to.x, 0f, to.z);

                    if (flat.sqrMagnitude > 0.0004f)
                    {
                        Quaternion look = Quaternion.LookRotation(flat.normalized, Vector3.up);
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, look, _turnSpeed * Time.deltaTime);
                    }

                    transform.position = Vector3.MoveTowards(prevPos, target, _speed * Time.deltaTime);

                    // 胶囊贴地：加死区 + 匀速逼近，避免与节点高度互相拉扯产生上下抖动
                    if (_physicsSafety && TryGround(transform.position, out float gy))
                    {
                        float goal = gy + 0.06f;
                        float diff = goal - transform.position.y;
                        if (Mathf.Abs(diff) > 0.06f && diff <= 0.5f)
                        {
                            Vector3 p = transform.position;
                            p.y = Mathf.MoveTowards(p.y, goal, 9f * Time.deltaTime);
                            transform.position = p;
                        }
                    }

                    if (_physicsSafety) ResolveSidePenetration();

                    float moved = Vector3.Distance(prevPos, transform.position);
                    if (_ignorePushTimer > 0f) _ignorePushTimer -= Time.deltaTime;

                    // 卡死自恢复：连续 0.4 秒几乎没动，就先关掉侧向推挤把路走通
                    if (moved < 0.006f) _stuckTime += Time.deltaTime;
                    else _stuckTime = 0f;
                    if (_stuckTime > 0.4f)
                    {
                        _stuckTime = 0f;
                        _ignorePushTimer = 0.6f;
                    }

                    _stepAccum += moved;
                    if (_stepAccum >= 2.2f)
                    {
                        _stepAccum = 0f;
                        SfxSynth.PlayStep();
                    }

                    bobPhase += Time.deltaTime * _bobFrequency;
                    ApplyWalkBob(bobPhase);

                    yield return null;
                }
            }

            ResetVisualPose();
            _routine = null;
            onComplete?.Invoke();
        }

        private IEnumerator BlockedRoutine()
        {
            const float duration = 0.38f;
            float elapsed = 0f;
            Quaternion baseRot = transform.rotation;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float shake = Mathf.Sin(u * Mathf.PI * 4f) * (1f - u) * 16f;
                float hop = Mathf.Sin(u * Mathf.PI) * 0.09f;

                if (_visualRoot != null)
                {
                    _visualRoot.localPosition = _visualBaseLocalPos + new Vector3(0f, hop, 0f);
                    _visualRoot.localRotation = _visualBaseLocalRot * Quaternion.Euler(0f, shake, 0f);
                }
                else
                {
                    transform.rotation = baseRot * Quaternion.Euler(0f, shake, 0f);
                }
                yield return null;
            }

            if (_visualRoot == null) transform.rotation = baseRot;
            ResetVisualPose();
            _feedbackRoutine = null;
        }

        private IEnumerator VictoryRoutine()
        {
            const float duration = 0.55f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float hop = Mathf.Sin(u * Mathf.PI) * 0.22f;
                float spin = Mathf.SmoothStep(0f, 360f, u);

                if (_visualRoot != null)
                {
                    _visualRoot.localPosition = _visualBaseLocalPos + new Vector3(0f, hop, 0f);
                    _visualRoot.localRotation = _visualBaseLocalRot * Quaternion.Euler(0f, spin, 0f);
                }
                yield return null;
            }

            ResetVisualPose();
            _feedbackRoutine = null;
        }

        private void ApplyWalkBob(float phase)
        {
            if (_visualRoot == null) return;
            float lift = Mathf.Abs(Mathf.Sin(phase)) * _bobHeight;
            float sway = Mathf.Sin(phase) * 4.5f;
            _visualRoot.localPosition = _visualBaseLocalPos + new Vector3(0f, lift, 0f);
            _visualRoot.localRotation = _visualBaseLocalRot * Quaternion.Euler(0f, 0f, sway);
        }

        private void ResetVisualPose()
        {
            if (_visualRoot == null) return;
            _visualRoot.localPosition = _visualBaseLocalPos;
            _visualRoot.localRotation = _visualBaseLocalRot;
        }
    }
}
