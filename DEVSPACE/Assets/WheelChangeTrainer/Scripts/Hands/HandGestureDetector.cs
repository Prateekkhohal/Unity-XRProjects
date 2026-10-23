using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;

namespace WheelChangeTrainer
{
    public enum HandGesture { None, Point, Fist, Pinch, ThumbsUp, OpenPalm }

    /// <summary>Lightweight pose classifier on XR Hands joints.
    /// Raises TrainingEvents.Gesture (sourceId = Left/Right, message = gesture) so steps can require
    /// e.g. a thumbs-up to confirm an inspection. Ratios are hand-size independent.</summary>
    public class HandGestureDetector : MonoBehaviour
    {
        [SerializeField] float extendedRatio = 1.45f;
        [SerializeField] float curledRatio = 1.25f;
        [SerializeField] float pinchDistance = 0.022f;
        [SerializeField] float thumbAwayDistance = 0.055f;
        [SerializeField] float holdTime = 0.35f;
        [SerializeField] bool raiseTrainingEvents = true;
        [SerializeField] bool logGestures;

        public event Action<Handedness, HandGesture> GestureStarted;
        public HandGesture Left => m_Current[0];
        public HandGesture Right => m_Current[1];

        static readonly List<XRHandSubsystem> s_Subsystems = new List<XRHandSubsystem>();

        XRHandSubsystem m_Subsystem;
        readonly HandGesture[] m_Candidate = new HandGesture[2];
        readonly float[] m_CandidateSince = new float[2];
        readonly HandGesture[] m_Current = new HandGesture[2];

        void Update()
        {
            if (m_Subsystem == null || !m_Subsystem.running)
            {
                m_Subsystem = null;
                s_Subsystems.Clear();
                SubsystemManager.GetSubsystems(s_Subsystems);
                foreach (var s in s_Subsystems)
                {
                    if (s.running) { m_Subsystem = s; break; }
                }
                if (m_Subsystem == null) return;
            }

            Process(m_Subsystem.leftHand, 0, Handedness.Left);
            Process(m_Subsystem.rightHand, 1, Handedness.Right);
        }

        void Process(XRHand hand, int index, Handedness handedness)
        {
            var g = hand.isTracked ? Classify(hand) : HandGesture.None;

            if (g != m_Candidate[index])
            {
                m_Candidate[index] = g;
                m_CandidateSince[index] = Time.time;
                return;
            }

            if (g == m_Current[index] || Time.time - m_CandidateSince[index] < holdTime) return;

            m_Current[index] = g;
            if (g == HandGesture.None) return;

            if (logGestures) Debug.Log($"[Gesture] {handedness}: {g}");
            GestureStarted?.Invoke(handedness, g);
            if (raiseTrainingEvents)
                TrainingEvents.Raise(TrainingEventType.Gesture, handedness.ToString(), null, 0f, g.ToString());
        }

        HandGesture Classify(XRHand hand)
        {
            if (!TryPos(hand, XRHandJointID.Wrist, out var wrist)) return HandGesture.None;
            if (!TryPos(hand, XRHandJointID.ThumbTip, out var thumbTip)) return HandGesture.None;
            if (!TryPos(hand, XRHandJointID.IndexTip, out var indexTip)) return HandGesture.None;
            if (!TryPos(hand, XRHandJointID.IndexProximal, out var indexKnuckle)) return HandGesture.None;

            Finger(hand, wrist, XRHandJointID.IndexProximal, XRHandJointID.IndexTip, out bool idxExt, out bool idxCurl);
            Finger(hand, wrist, XRHandJointID.MiddleProximal, XRHandJointID.MiddleTip, out bool midExt, out bool midCurl);
            Finger(hand, wrist, XRHandJointID.RingProximal, XRHandJointID.RingTip, out bool ringExt, out bool ringCurl);
            Finger(hand, wrist, XRHandJointID.LittleProximal, XRHandJointID.LittleTip, out bool litExt, out bool litCurl);

            if (Vector3.Distance(thumbTip, indexTip) < pinchDistance) return HandGesture.Pinch;

            bool othersCurled = midCurl && ringCurl && litCurl;
            if (idxExt && othersCurled) return HandGesture.Point;

            if (idxCurl && othersCurled)
            {
                bool thumbAway = Vector3.Distance(thumbTip, indexKnuckle) > thumbAwayDistance;
                bool thumbUp = thumbTip.y - wrist.y > 0.05f;
                return thumbAway && thumbUp ? HandGesture.ThumbsUp : HandGesture.Fist;
            }

            if (idxExt && midExt && ringExt && litExt) return HandGesture.OpenPalm;
            return HandGesture.None;
        }

        void Finger(XRHand hand, Vector3 wrist, XRHandJointID knuckle, XRHandJointID tip, out bool extended, out bool curled)
        {
            extended = curled = false;
            if (!TryPos(hand, knuckle, out var k) || !TryPos(hand, tip, out var t)) return;
            float ratio = Vector3.Distance(t, wrist) / Mathf.Max(1e-4f, Vector3.Distance(k, wrist));
            extended = ratio > extendedRatio;
            curled = ratio < curledRatio;
        }

        static bool TryPos(XRHand hand, XRHandJointID id, out Vector3 position)
        {
            position = default;
            if (hand.GetJoint(id).TryGetPose(out Pose pose))
            {
                position = pose.position;
                return true;
            }
            return false;
        }
    }
}
