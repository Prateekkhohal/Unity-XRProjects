using System;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace WheelChangeTrainer
{
    /// <summary>
    /// Socket tool that seats onto a fastener and turns it by levering around the fastener axis.
    /// Manual = lug wrench (no ratchet, tool follows the nut). Ratchet = free back-swing,
    /// trigger flips direction. Powered = impact gun, hold trigger to spin.
    /// Torque wrench mode clicks at the set value. Wrong socket size is rejected and logged.
    ///
    /// Setup: socketHead is an empty at the socket opening, +Y pointing from the nut back into the tool body.
    /// </summary>
    [RequireComponent(typeof(TrainingId))]
    public class WrenchTool : XRGrabInteractable
    {
        public enum DriveMode { Manual, Ratchet, Powered }

        [Header("Tool")]
        [SerializeField] string sizeId = "19mm";
        [SerializeField] Transform socketHead;
        [SerializeField] DriveMode driveMode = DriveMode.Manual;
        [Tooltip("Max torque a person can apply with this lever / tool (Nm).")]
        [SerializeField] float maxTorque = 220f;
        [SerializeField] bool ratchetTightens = true;

        [Header("Torque wrench")]
        [SerializeField] bool isTorqueWrench;
        [SerializeField] float clickTorque = 110f;
        [SerializeField] TMP_Text readout;

        [Header("Powered")]
        [SerializeField] float poweredDegreesPerSecond = 900f;
        [SerializeField] bool poweredTightens = true;

        [Header("Engagement")]
        [SerializeField] float engageRadius = 0.03f;
        [SerializeField] float engageAngle = 30f;
        [Tooltip("Pull the hand this far out along the axis to lift the tool off.")]
        [SerializeField] float pullOffDistance = 0.1f;
        [SerializeField] float minLeverRadius = 0.04f;
        [SerializeField] float reengageCooldown = 0.6f;
        [SerializeField] float maxDegreesPerFrame = 25f;

        public Fastener Engaged { get; private set; }
        public string ToolId => (m_Id != null ? m_Id : (m_Id = GetComponent<TrainingId>())).Id;
        public string SizeId => sizeId;
        public bool RatchetTightens => ratchetTightens;
        public event Action<float> TorqueReadout;

        TrainingId m_Id;
        Rigidbody m_Body;
        Quaternion m_AlignedRelToMount;
        Vector3 m_HeadOffsetLocal;
        float m_ToolAngle;
        Vector3 m_PrevLever;
        bool m_HasPrev;
        float m_GripAlong;
        bool m_StoredThrow;
        bool m_Driving;
        bool m_Clicked;
        float m_DisengageTime = -10f;
        float m_WrongToolTime = -10f;
        float m_HapticAccum;
        float m_RatchetAccum;

        protected override void Awake()
        {
            base.Awake();
            m_Id = GetComponent<TrainingId>();
            m_Body = GetComponent<Rigidbody>();
            if (!socketHead) socketHead = transform;
            UpdateReadout(0f);
        }

        // ------------------------------------------------------------ XRI callbacks

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            m_HasPrev = false;
            if (!(args.interactorObject is XRSocketInteractor))
                TrainingEvents.Raise(TrainingEventType.Grabbed, ToolId);
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);
            m_HasPrev = false;
            m_Driving = false;
            // XRGrabInteractable restores the pre-grab kinematic state; override it with ours.
            if (m_Body && !isSelected) m_Body.isKinematic = Engaged != null;
        }

        protected override void OnActivated(ActivateEventArgs args)
        {
            base.OnActivated(args);
            if (driveMode == DriveMode.Powered)
            {
                m_Driving = true;
            }
            else if (driveMode == DriveMode.Ratchet)
            {
                ratchetTightens = !ratchetTightens;
                FeedbackManager.Play(FeedbackSound.Click, transform.position);
                TrainingEvents.RaiseNotice(ToolId, ratchetTightens ? "Ratchet set to TIGHTEN" : "Ratchet set to LOOSEN");
            }
        }

        protected override void OnDeactivated(DeactivateEventArgs args)
        {
            base.OnDeactivated(args);
            m_Driving = false;
        }

        public void ToggleDirection()
        {
            ratchetTightens = !ratchetTightens;
            poweredTightens = !poweredTightens;
        }

        public override void ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase updatePhase)
        {
            base.ProcessInteractable(updatePhase);

            if (updatePhase == XRInteractionUpdateOrder.UpdatePhase.Dynamic)
            {
                if (Engaged != null) UpdateEngaged();
                else TryEngage();
            }

            if (Engaged != null &&
                (updatePhase == XRInteractionUpdateOrder.UpdatePhase.Dynamic ||
                 updatePhase == XRInteractionUpdateOrder.UpdatePhase.OnBeforeRender))
            {
                ApplyEngagedPose();
            }
        }

        // ------------------------------------------------------------ engagement

        void TryEngage()
        {
            if (!isSelected || Time.time - m_DisengageTime < reengageCooldown) return;

            Fastener best = null;
            float bestDist = engageRadius;
            foreach (var f in Fastener.All)
            {
                if (f == null || f.State == FastenerState.Detached) continue;
                float d = Vector3.Distance(socketHead.position, f.EngagePoint);
                if (d > bestDist) continue;
                if (Vector3.Angle(socketHead.up, f.Axis) > engageAngle) continue;
                best = f;
                bestDist = d;
            }
            if (best == null) return;

            if (best.SizeId != sizeId)
            {
                if (Time.time - m_WrongToolTime > 3f)
                {
                    m_WrongToolTime = Time.time;
                    FeedbackManager.Play(FeedbackSound.Error, socketHead.position, 0.5f);
                    TrainingEvents.RaiseMistake(MistakeType.WrongTool, ToolId,
                        $"{sizeId} socket doesn't fit a {best.SizeId} nut.", 5f, best.Id);
                }
                return;
            }

            Engage(best);
        }

        void Engage(Fastener f)
        {
            Engaged = f;
            m_StoredThrow = throwOnDetach;
            throwOnDetach = false;
            trackPosition = false;
            trackRotation = false;

            m_HeadOffsetLocal = Quaternion.Inverse(transform.rotation) * (socketHead.position - transform.position);
            Quaternion aligned = Quaternion.FromToRotation(socketHead.up, f.Axis) * transform.rotation;
            m_AlignedRelToMount = Quaternion.Inverse(f.MountRotation) * aligned;

            m_ToolAngle = 0f;
            m_HasPrev = false;
            m_Clicked = f.Torque >= clickTorque;
            if (m_Body) m_Body.isKinematic = true;

            ApplyEngagedPose();
            FeedbackManager.Play(FeedbackSound.Snap, socketHead.position, 0.7f);
            FeedbackManager.Haptic(this, 0.35f, 0.05f);
            TrainingEvents.Raise(TrainingEventType.ToolEngaged, ToolId, f.Id);
            UpdateReadout(f.Torque);
        }

        public void Disengage()
        {
            if (Engaged == null) return;
            var f = Engaged;
            Engaged = null;
            trackPosition = true;
            trackRotation = true;
            throwOnDetach = m_StoredThrow;
            m_DisengageTime = Time.time;
            m_HasPrev = false;
            m_Driving = false;
            if (!isSelected && m_Body) m_Body.isKinematic = false;
            TrainingEvents.Raise(TrainingEventType.ToolDisengaged, ToolId, f.Id);
        }

        void UpdateEngaged()
        {
            var f = Engaged;
            if (f == null || f.State == FastenerState.Detached)
            {
                Disengage();
                return;
            }
            if (!isSelected)
            {
                m_HasPrev = false; // tool hangs on the nut
                return;
            }

            var interactor = firstInteractorSelecting;
            Vector3 hand = interactor.GetAttachTransform(this).position;
            Vector3 axis = f.Axis;
            Vector3 fromCenter = hand - f.EngagePoint;
            float along = Vector3.Dot(fromCenter, axis);

            if (m_HasPrev && along - m_GripAlong > pullOffDistance)
            {
                Disengage();
                return;
            }

            if (driveMode == DriveMode.Powered)
            {
                if (!m_HasPrev) { m_GripAlong = along; m_HasPrev = true; }
                if (m_Driving)
                {
                    float dir = poweredTightens ? 1f : -1f;
                    float applied = f.ApplyRotation(dir * poweredDegreesPerSecond * Time.deltaTime, ToolId, maxTorque);
                    FeedbackManager.Haptic(interactor, Mathf.Approximately(applied, 0f) ? 0.8f : 0.35f, 0.03f);
                    m_RatchetAccum += Mathf.Abs(applied);
                    if (m_RatchetAccum > 90f) { m_RatchetAccum = 0f; FeedbackManager.Play(FeedbackSound.Ratchet, socketHead.position, 0.8f); }
                    AfterTorque(f, interactor);
                }
                return;
            }

            Vector3 lever = Vector3.ProjectOnPlane(fromCenter, axis);
            if (lever.magnitude < minLeverRadius) { m_HasPrev = false; return; }
            lever.Normalize();

            if (!m_HasPrev)
            {
                m_PrevLever = lever;
                m_GripAlong = along;
                m_HasPrev = true;
                return;
            }

            float delta = Mathf.Clamp(Vector3.SignedAngle(m_PrevLever, lever, axis), -maxDegreesPerFrame, maxDegreesPerFrame);
            m_PrevLever = lever;
            if (Mathf.Abs(delta) < 0.02f) return;

            if (driveMode == DriveMode.Ratchet)
            {
                bool drive = ratchetTightens ? delta > 0f : delta < 0f;
                if (drive)
                {
                    float applied = f.ApplyRotation(delta, ToolId, maxTorque);
                    m_ToolAngle += applied;
                    if (Mathf.Abs(applied) < Mathf.Abs(delta) * 0.5f) FeedbackManager.Haptic(interactor, 0.6f, 0.02f);
                }
                else
                {
                    m_ToolAngle += delta; // free back-swing
                    m_RatchetAccum += Mathf.Abs(delta);
                    if (m_RatchetAccum >= 12f)
                    {
                        m_RatchetAccum = 0f;
                        FeedbackManager.Play(FeedbackSound.Ratchet, socketHead.position, 0.6f);
                        FeedbackManager.Haptic(interactor, 0.1f, 0.01f);
                    }
                }
            }
            else
            {
                float applied = f.ApplyRotation(delta, ToolId, maxTorque);
                m_ToolAngle += applied;
                if (Mathf.Abs(applied) < Mathf.Abs(delta) * 0.5f) FeedbackManager.Haptic(interactor, 0.6f, 0.02f);
            }

            m_HapticAccum += Mathf.Abs(delta);
            if (m_HapticAccum >= 20f)
            {
                m_HapticAccum = 0f;
                FeedbackManager.Haptic(interactor, 0.15f, 0.015f);
            }

            AfterTorque(f, interactor);
        }

        void AfterTorque(Fastener f, IXRSelectInteractor interactor)
        {
            if (isTorqueWrench)
            {
                if (!m_Clicked && f.Torque >= clickTorque)
                {
                    m_Clicked = true;
                    FeedbackManager.Play(FeedbackSound.TorqueClick, socketHead.position);
                    FeedbackManager.Haptic(interactor, 1f, 0.12f);
                    TrainingEvents.Raise(TrainingEventType.TorqueClick, ToolId, f.Id, f.Torque);
                }
                else if (f.Torque < clickTorque * 0.9f)
                {
                    m_Clicked = false;
                }
            }
            UpdateReadout(f.Torque);
        }

        void ApplyEngagedPose()
        {
            var f = Engaged;
            if (f == null) return;
            Quaternion baseRot = f.MountRotation * m_AlignedRelToMount;
            Quaternion rot = Quaternion.AngleAxis(m_ToolAngle, f.Axis) * baseRot;
            Vector3 pos = f.EngagePoint - rot * m_HeadOffsetLocal;
            transform.SetPositionAndRotation(pos, rot);
        }

        void UpdateReadout(float torque)
        {
            TorqueReadout?.Invoke(torque);
            if (readout == null) return;
            readout.text = isTorqueWrench ? $"{torque:0} Nm\nset {clickTorque:0}" : $"{torque:0} Nm";
        }
    }
}
