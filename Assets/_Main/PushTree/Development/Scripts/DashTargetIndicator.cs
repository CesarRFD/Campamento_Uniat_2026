namespace _Main.PushTree.Development.Scripts
{
    using System.Collections;
    using UnityEngine;

    public class DashTargetIndicator : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private DashForce dashForce;
        [SerializeField] private PlayerDash playerDash;
        [SerializeField] private SpriteRenderer targetSpriteRenderer;

        [Header("Posición")]
        [SerializeField] private float heightOffset = 0.05f;

        [Header("Visibilidad")]
        [SerializeField, Min(0f)] private float hideDelay = 0.5f;

        [SerializeField, Min(0.01f)]
        private float fadeInDuration = 0.15f;

        [SerializeField, Min(0.01f)]
        private float fadeOutDuration = 0.3f;

        private Coroutine _fadeCoroutine;

        private bool _isShowingTarget;

        private void Awake()
        {
            if (dashForce == null)
                dashForce = FindFirstObjectByType<DashForce>();

            if (playerDash == null)
                playerDash = FindFirstObjectByType<PlayerDash>();

            if (targetSpriteRenderer == null)
            {
                targetSpriteRenderer =
                    GetComponent<SpriteRenderer>();
            }

            SetAlpha(0f);
        }

        private void OnEnable()
        {
            if (dashForce == null)
                return;

            dashForce.ChargeStarted += OnChargeStarted;
            dashForce.DashStarted += OnDashStarted;
            dashForce.DashCancelled += OnDashCancelled;
            dashForce.ChargeExpired += OnChargeExpired;
        }

        private void OnDisable()
        {
            if (dashForce != null)
            {
                dashForce.ChargeStarted -= OnChargeStarted;
                dashForce.DashStarted -= OnDashStarted;
                dashForce.DashCancelled -= OnDashCancelled;
                dashForce.ChargeExpired -= OnChargeExpired;
            }

            if (_fadeCoroutine != null)
            {
                StopCoroutine(_fadeCoroutine);
                _fadeCoroutine = null;
            }

            _isShowingTarget = false;
            SetAlpha(0f);
        }
        
        private void OnChargeExpired()
        {
            _isShowingTarget = false;
            HideTarget();
        }

        private void Update()
        {
            if (!_isShowingTarget)
                return;

            UpdateTargetPosition();
        }

        private void OnChargeStarted()
        {
            _isShowingTarget = true;

            UpdateTargetPosition();
            ShowTarget();
        }

        private void OnDashStarted(float chargeValue)
        {
            // Conserva la posición exacta donde terminará el dash.
            UpdateTargetPosition(chargeValue);

            // Deja de actualizar la posición inmediatamente.
            _isShowingTarget = false;

            // Desaparece sin esperar el Hide Delay.
            HideTargetImmediately();
        }
        
        private void HideTargetImmediately()
        {
            StartFade(
            targetAlpha: 0f,
            delay: 0f,
            duration: fadeOutDuration
            );
        }

        private void OnDashCancelled()
        {
            _isShowingTarget = false;
            HideTarget();
        }

        private void UpdateTargetPosition()
        {
            if (dashForce == null)
                return;

            UpdateTargetPosition(
                dashForce.ChargeValue
            );
        }

        private void UpdateTargetPosition(float chargeValue)
        {
            if (playerDash == null)
                return;

            bool destinationFound =
                playerDash.TryCalculateDashDestination(
                    chargeValue,
                    out Vector3 destination
                );

            if (!destinationFound)
                return;

            destination.y += heightOffset;

            transform.position = destination;
        }

        private void ShowTarget()
        {
            StartFade(
                targetAlpha: 1f,
                delay: 0f,
                duration: fadeInDuration
            );
        }

        private void HideTarget()
        {
            StartFade(
            targetAlpha: 0f,
            delay: hideDelay,
            duration: fadeOutDuration
            );
        }

        private void StartFade(
            float targetAlpha,
            float delay,
            float duration)
        {
            if (targetSpriteRenderer == null)
                return;

            if (_fadeCoroutine != null)
            {
                StopCoroutine(_fadeCoroutine);
                _fadeCoroutine = null;
            }

            _fadeCoroutine = StartCoroutine(
                FadeRoutine(
                    targetAlpha,
                    delay,
                    duration
                )
            );
        }

        private IEnumerator FadeRoutine(
            float targetAlpha,
            float delay,
            float duration)
        {
            if (delay > 0f)
                yield return new WaitForSeconds(delay);

            if (targetSpriteRenderer == null)
            {
                _fadeCoroutine = null;
                yield break;
            }

            float initialAlpha =
                targetSpriteRenderer.color.a;

            float elapsedTime = 0f;

            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;

                float progress = Mathf.Clamp01(
                    elapsedTime / duration
                );

                float currentAlpha = Mathf.Lerp(
                    initialAlpha,
                    targetAlpha,
                    progress
                );

                SetAlpha(currentAlpha);

                yield return null;
            }

            SetAlpha(targetAlpha);

            if (targetAlpha <= 0f)
                _isShowingTarget = false;

            _fadeCoroutine = null;
        }

        private void SetAlpha(float alpha)
        {
            if (targetSpriteRenderer == null)
                return;

            Color spriteColor =
                targetSpriteRenderer.color;

            spriteColor.a =
                Mathf.Clamp01(alpha);

            targetSpriteRenderer.color =
                spriteColor;
        }
    }
}