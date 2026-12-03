using UnityEngine;

namespace Xunyi.Level
{
    /// <summary>
    /// 协同解谜 NPC：蓑笠翁摆渡船。固定行为模式：
    ///   停在远岸 → 行者站上「呼船台」时撑船靠向近岸 → 行者登船后自动摆渡到对岸 → 停靠远岸等待下一次呼唤。
    /// 通道 0 = 船停靠近岸（可上船）；通道 1 = 船停靠远岸（可下船）。
    /// 行者登船后站在船上的节点上随船移动；玩家必须配合船的往返节奏才能渡过水面。
    /// </summary>
    public sealed class ShuttleNpc : PuzzleMechanism
    {
        private enum State { Far, ToNear, Near, ToFar }

        [SerializeField] private Transform _raft;
        [SerializeField] private Transform _nearPoint;
        [SerializeField] private Transform _farPoint;
        [Tooltip("行者站在这些节点索引上即“呼船”")]
        [SerializeField] private int[] _callNodeIndices;
        [SerializeField] private float _speed = 5.5f;
        [SerializeField] private float _boardDelay = 0.8f;

        private State _state = State.Far;
        private float _timer;

        public override bool IsAligned => _state == State.Near;
        public override bool IsInteracting => false;
        public override bool IsOpen(int channel) => channel == 1 ? _state == State.Far : _state == State.Near;
        public override bool HasAnyOpenChannel => _state == State.Near || _state == State.Far;

        private bool CallerPresent
        {
            get
            {
                if (_callNodeIndices == null) return false;
                int idx = Level1Director.CurrentNodeIndex;
                for (int i = 0; i < _callNodeIndices.Length; i++)
                    if (_callNodeIndices[i] == idx) return true;
                return false;
            }
        }

        private bool PassengerAboard =>
            Level1Director.CurrentNode != null && _raft != null && Level1Director.CurrentNode.IsChildOf(_raft);

        private void Update()
        {
            if (_raft == null) return;

            switch (_state)
            {
                case State.Far:
                    if (CallerPresent && _nearPoint != null)
                    {
                        _state = State.ToNear;
                        Xunyi.Audio.SfxSynth.PlaySlideMove();
                    }
                    break;

                case State.ToNear:
                    if (MoveTo(_nearPoint))
                    {
                        _state = State.Near;
                        _timer = 0f;
                        NotifyStateChanged();
                    }
                    break;

                case State.Near:
                    if (PassengerAboard)
                    {
                        _timer += Time.deltaTime;
                        if (_timer >= _boardDelay && _farPoint != null)
                        {
                            _state = State.ToFar;
                            Xunyi.Audio.SfxSynth.PlaySlideMove();
                        }
                    }
                    break;

                case State.ToFar:
                    if (MoveTo(_farPoint))
                    {
                        _state = State.Far;
                        NotifyStateChanged();
                    }
                    break;
            }

            TickVisualFeedback();
        }

        private bool MoveTo(Transform point)
        {
            Vector3 target = point.position;
            _raft.position = Vector3.MoveTowards(_raft.position, target, _speed * Time.deltaTime);
            return (_raft.position - target).sqrMagnitude < 0.0004f;
        }
    }
}
