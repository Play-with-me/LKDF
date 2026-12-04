using UnityEngine;

namespace CuuChau.Data
{
    /// <summary>
    /// Hệ quy chiếu chuyển động thủ tục thống nhất (SSOT Motion Tokens) cho Cửu Châu Ẩn Kiếm,
    /// kết hợp 12 Nguyên Tắc Hoạt Họa Disney (disney-animation-rule-skill) và chuẩn kỹ thuật
    /// chuyển động Emil Kowalski (improve-animations / fixing-motion-performance / game-feel):
    /// - Mọi hàm đều thuần toán học f(t, params), 0 cấp phát bộ nhớ, độc lập thứ tự khung hình.
    /// - Không bao giờ dùng scale(0) (khởi điểm tối thiểu 0.92..0.96) hoặc ease-in cho giao diện.
    /// - Tách riêng đường cong lấy đà (Anticipation), bung nhanh (EaseOutStrong), trượt ngăn kéo (EaseDrawer)
    ///   và dao động tắt dần dạng đóng (EvaluateDampedSpring) cho phần dư chấn (Follow-through).
    /// </summary>
    public static class CuuChauMotionTokens
    {
        // Chuẩn ngân sách thời lượng (Emil Kowalski AUDIT.md §2 — toàn bộ UI dưới 300ms)
        public const float PressDurationSec = 0.115f;
        public const float TooltipOpenDurationSec = 0.145f;
        public const float TooltipWarmWindowSec = 0.42f;
        public const float PanelDrawerDurationSec = 0.210f;
        public const float StaggerCardDealStepSec = 0.045f;
        public const float StaggerStageTileStepSec = 0.036f;

        // Hệ số biến dạng vật lý an toàn (AUDIT.md §3 — không bao giờ scale(0))
        public const float EntryMinScale = 0.935f;
        public const float PressActiveScale = 0.968f;

        /// <summary>
        /// Đường cong Ease-Out mạnh tương đương cubic-bezier(0.23, 1, 0.32, 1) (Quintic/Cubic blend):
        /// Khởi tốc tức thì ngay khung hình đầu tiên, giảm tốc mượt khi về đích.
        /// </summary>
        public static float EaseOutStrong(float t)
        {
            t = Mathf.Clamp01(t);
            float inv = 1f - t;
            float cubic = 1f - inv * inv * inv;
            float quint = 1f - inv * inv * inv * inv * inv;
            return Mathf.LerpUnclamped(cubic, quint, 0.58f);
        }

        /// <summary>
        /// Đường cong trượt khay / cuộn lụa tương đương cubic-bezier(0.32, 0.72, 0, 1).
        /// </summary>
        public static float EaseDrawer(float t)
        {
            t = Mathf.Clamp01(t);
            return EvaluateCubicBezierY(t, 0.32f, 0.72f, 0.0f, 1.0f);
        }

        /// <summary>
        /// Đường cong dịch chuyển giữa 2 vị trí trên bàn tương đương cubic-bezier(0.77, 0, 0.175, 1).
        /// </summary>
        public static float EaseInOutMove(float t)
        {
            t = Mathf.Clamp01(t);
            return EvaluateCubicBezierY(t, 0.77f, 0.0f, 0.175f, 1.0f);
        }

        /// <summary>
        /// Chỉ dùng riêng cho pha Lấy Đà ngắn (35–55ms) trước khi phóng bài/ra đòn (Disney Principle #2: Anticipation).
        /// </summary>
        public static float EaseInAnticipation(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (2.2f - 1.2f * t);
        }

        /// <summary>
        /// Nhịp bung quá đà tinh tế rồi thu về đích (Disney Principle #5 &amp; game-feel EaseOutBack).
        /// Mặc định overshoot = 1.12f (chỉ vượt ~3–4% biên độ, không nảy hoạt hình lòe loẹt).
        /// </summary>
        public static float EaseOutBackSubtle(float t, float overshoot = 1.12f)
        {
            t = Mathf.Clamp01(t);
            float c1 = overshoot;
            float c3 = c1 + 1f;
            float m = t - 1f;
            return 1f + c3 * m * m * m + c1 * m * m;
        }

        /// <summary>
        /// Bộ giải lò xo tắt dần dạng đóng (Closed-form Damped Harmonic Oscillator — Disney Implementation Patterns):
        /// Trả về độ lệch từ 1 -&gt; 0 (nhân với biên độ chấn động/thu hồi để tạo Follow-through không tích lũy sai số frame).
        /// </summary>
        public static float EvaluateDampedOscillation(float elapsedSec, float angularFreq = 26f, float dampingRatio = 0.52f)
        {
            if (elapsedSec <= 0f) return 1f;
            float zeta = Mathf.Clamp(dampingRatio, 0.05f, 0.99f);
            float wn = Mathf.Max(1f, angularFreq);
            float wd = wn * Mathf.Sqrt(1f - zeta * zeta);
            float env = Mathf.Exp(-zeta * wn * elapsedSec);
            if (env < 0.0005f) return 0f;
            return env * (Mathf.Cos(wd * elapsedSec) + (zeta / Mathf.Sqrt(1f - zeta * zeta)) * Mathf.Sin(wd * elapsedSec));
        }

        /// <summary>
        /// Nội suy Hermite bậc 3 bảo toàn cả vị trí lẫn vận tốc tại điểm nối giữa các pha (Boundary Continuity).
        /// </summary>
        public static Vector2 HermitePosition(Vector2 p0, Vector2 m0, Vector2 p1, Vector2 m1, float t)
        {
            t = Mathf.Clamp01(t);
            float t2 = t * t;
            float t3 = t2 * t;
            float h00 = 2f * t3 - 3f * t2 + 1f;
            float h10 = t3 - 2f * t2 + t;
            float h01 = -2f * t3 + 3f * t2;
            float h11 = t3 - t2;
            return h00 * p0 + h10 * m0 + h01 * p1 + h11 * m1;
        }

        /// <summary>
        /// Đạo hàm giải tích của đường cong Hermite bậc 3 để suy ra góc nghiêng tiếp tuyến và biến dạng theo vận tốc.
        /// </summary>
        public static Vector2 HermiteTangent(Vector2 p0, Vector2 m0, Vector2 p1, Vector2 m1, float t)
        {
            t = Mathf.Clamp01(t);
            float t2 = t * t;
            float dh00 = 6f * t2 - 6f * t;
            float dh10 = 3f * t2 - 4f * t + 1f;
            float dh01 = -6f * t2 + 6f * t;
            float dh11 = 3f * t2 - 2f * t;
            return dh00 * p0 + dh10 * m0 + dh01 * p1 + dh11 * m1;
        }

        /// <summary>
        /// Squash &amp; Stretch bảo toàn diện tích biểu kiến (x * y ≈ 1) và kẹp biên an toàn để chữ không bao giờ nhòe.
        /// </summary>
        public static Vector3 VolumePreservingScale(float baseUniformScale, float primaryAxisStretch, float maxDeviation = 0.08f)
        {
            float clampedStretch = Mathf.Clamp(primaryAxisStretch, 1f - maxDeviation, 1f + maxDeviation);
            float crossSquash = 1f / Mathf.Max(0.5f, clampedStretch);
            return new Vector3(baseUniformScale * crossSquash, baseUniformScale * clampedStretch, 1f);
        }

        /// <summary>
        /// Lực cản phi tuyến êm ái khi kéo thẻ bài chưa đủ điều kiện hoặc chạm biên (AUDIT.md §4: Rising Friction via tanh).
        /// </summary>
        public static float SoftResistanceOffset(float rawDeltaPx, float maxExcursionPx = 16f, float softnessPx = 28f)
        {
            if (Mathf.Abs(rawDeltaPx) < 0.001f) return 0f;
            float x = rawDeltaPx / Mathf.Max(1f, softnessPx);
            float e2x = Mathf.Exp(Mathf.Clamp(2f * x, -12f, 12f));
            float tanh = (e2x - 1f) / (e2x + 1f);
            return tanh * maxExcursionPx;
        }

        /// <summary>
        /// Tính y(x) của đường cong Cubic Bezier (0,0) -&gt; (x1,y1) -&gt; (x2,y2) -&gt; (1,1) bằng 4 vòng lặp Newton-Raphson.
        /// </summary>
        public static float EvaluateCubicBezierY(float x, float x1, float y1, float x2, float y2)
        {
            if (x <= 0f) return 0f;
            if (x >= 1f) return 1f;

            float s = x;
            for (int i = 0; i < 4; i++)
            {
                float curX = SampleBezier(s, x1, x2) - x;
                if (Mathf.Abs(curX) < 1e-4f) break;
                float dx = SampleBezierDerivative(s, x1, x2);
                if (Mathf.Abs(dx) < 1e-5f) break;
                s = Mathf.Clamp01(s - curX / dx);
            }
            return SampleBezier(s, y1, y2);
        }

        private static float SampleBezier(float t, float p1, float p2)
        {
            float inv = 1f - t;
            return 3f * inv * inv * t * p1 + 3f * inv * t * t * p2 + t * t * t;
        }

        private static float SampleBezierDerivative(float t, float p1, float p2)
        {
            float inv = 1f - t;
            return 3f * inv * inv * p1 + 6f * inv * t * (p2 - p1) + 3f * t * t * (1f - p2);
        }
    }
}
