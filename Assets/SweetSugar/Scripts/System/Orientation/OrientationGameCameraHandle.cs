// // ©2015 - Present Candy Smith
// // All rights reserved
// // Redistribution of this software is strictly not allowed.
// // Copy of this software can be obtained from unity asset store only.
// // THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// // IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// // FITNESS FOR A PARTICULAR PURPOSE AND NON-INFRINGEMENT. IN NO EVENT SHALL THE
// // AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// // LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// // OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
// // THE SOFTWARE.

using System.Collections;
using System.Linq;
using SweetSugar.Scripts.Core;
using UnityEngine;

namespace SweetSugar.Scripts.System.Orientation
{
    /// <summary>
    /// Changes camera size depending from field size and orientation
    /// </summary>
    [ExecuteInEditMode]
    public class OrientationGameCameraHandle : MonoBehaviour
    {
        public Camera mainCamera;
        public RectTransform topPanel;
        public RectTransform bottomPanel;

        public RectTransform[] panelsVertical;
        public RectTransform[] panelsHorizontal;
        public RectTransform[] panelsHorizontalHD;

        public OrientationActivator orientationActivator;
        private Rect layoutRect;
        private Vector3 screenCenter;
        private bool levelLoaded;
        private float latestSize;
        private ScreenOrientation previousOrientation;
        public static ScreenOrientation currentOrientation;

        public Vector2 offsetFieldPosition;

        void OnEnable()
        {
            OrientationListener.OnOrientationChanged += OnOrientationChanged;
            LevelManager.OnWaitForTutorial += OnSublevelChanged;
            LevelManager.OnLevelLoaded += OnLevelLoaded;
            LevelManager.OnSublevelChanged += OnSublevelChanged;

        }

        private void OnSublevelChanged()
        {
            previousOrientation = ScreenOrientation.AutoRotation;
        }

        private void OnLevelLoaded()
        {
            scroll = LevelManager.THIS.field.fieldData.scrollLevel;
            levelLoaded = true;
        }

        void OnDisable()
        {
            OrientationListener.OnOrientationChanged -= OnOrientationChanged;
            LevelManager.OnWaitForTutorial -= OnSublevelChanged;
            LevelManager.OnLevelLoaded -= OnLevelLoaded;
            LevelManager.OnSublevelChanged -= OnSublevelChanged;

        }

        public Vector3 GetCenter(bool vertical = false)
        {
            previousOrientation = currentOrientation;
            var transform1 = orientationActivator.GetCurrentPanels().First();
            var transform2 = orientationActivator.GetCurrentPanels()?.Last();
            var leftRect = RectTransformToWorldSpace(transform1);
            var rightRect = RectTransformToWorldSpace(transform2);
            var rect1 = leftRect;
            var rect2 = rightRect;
            var position = Vector2.zero;
            if (rightRect.size == Vector2.zero)
            {
                position = new Vector2(Screen.width, Screen.height);
                rect2 = new Rect(mainCamera.ScreenToWorldPoint(position).x, 0, 0, 0);
            }
            if (!vertical)
            {
                var v = mainCamera.WorldToScreenPoint(new Vector3(rect1.xMax, 0, 0));
                var v2 = mainCamera.WorldToScreenPoint(new Vector3(rect2.xMin, mainCamera.orthographicSize * 2, 0));
                layoutRect = new Rect(v.x, 0, v2.x - v.x, v2.y - v.y);
            }
            else
            {
                layoutRect = new Rect(rect1.xMax, rect1.yMax, rect2.yMin - rect1.xMax, rect1.width);
            }

            var screenToWorldPoint = mainCamera.ScreenToWorldPoint(layoutRect.center);
            if(scroll) screenToWorldPoint = mainCamera.ScreenToWorldPoint(layoutRect.min);
            return screenToWorldPoint + (Vector3)offsetFieldPosition;
        }

        private bool f;
        private bool scroll;

        void OnOrientationChanged(ScreenOrientation orientation)
        {
            currentOrientation = orientation;
            // DefineLayoutRect();
            if (!Application.isPlaying) return;
            if (!levelLoaded) return;
            if ((int)LevelManager.THIS.gameStatus < 2) return;
            if (orientation != previousOrientation)
            {
                f = true;
                StartCoroutine(OrientationChangeDelay());
            }
        }

        IEnumerator OrientationChangeDelay()
        {
            yield return new WaitForSeconds(0.3f);
            var cameraParameters = GetCameraParameters();
            StartCoroutine(SmoothZooming(cameraParameters.size));

            if (LevelManager.THIS.gameStatus != GameState.ChangeSubLevel && LevelManager.THIS.gameStatus != GameState.WaitForPopup)
                mainCamera.transform.position = cameraParameters.position;
            if(f)
            {
                yield return new WaitForEndOfFrame();
                f = false;
                StartCoroutine(OrientationChangeDelay());
            }
        }

        public struct CameraParameters
        {
            public float size;
            public Vector2 position;
        }

        public CameraParameters GetCameraParameters()
        {
            var cameraParameters = new CameraParameters();
            if (currentOrientation == ScreenOrientation.LandscapeLeft)
            {
                var fieldRect = ReferenceFieldRect(LevelManager.THIS.field.GetFieldRect());
                var h = fieldRect.height / 2 + 0.5f;
                var topRectTransform = orientationActivator.GetCurrentPanels().FirstOrDefault();
                var topRect = GetWorldRect(topRectTransform);
                topRect = RectTransformToWorldSpace(topRectTransform);

                var w = fieldRect.width * Screen.height / Screen.width / 2 + 2f;
                var maxLength = Mathf.Max(h, w);
                if (scroll) maxLength = Mathf.Clamp(maxLength, 3, 5);
                cameraParameters.size = Mathf.Clamp(maxLength, 3, maxLength);
                Vector2 offsetPosition = GetCenterOffset();
                cameraParameters.position = LevelManager.THIS.field.GetPosition() + offsetPosition;
            }

            if (currentOrientation == ScreenOrientation.Portrait)
            {
                var topRectTransform = orientationActivator.GetCurrentPanels().FirstOrDefault();
                var transform2 = orientationActivator.GetCurrentPanels()?.Last();
                previousOrientation = currentOrientation;

                var topRect = GetWorldRect(topRectTransform);
                var bottomRect = GetWorldRect(transform2);

                var fieldRect = ReferenceFieldRect(LevelManager.THIS.field.GetFieldRect());
                var centerRect = new Rect(topRect.xMin, topRect.yMax, topRect.xMax, bottomRect.yMin - topRect.yMax);
                topRect = RectTransformToWorldSpace(topRectTransform);

                var h = fieldRect.width * Screen.height / Screen.width / 2 + 1.5f;
                var w = (fieldRect.height + topRect.height * 2) / 2 + 1.5f;
                var maxLength = Mathf.Max(h, w);
                // Royal Aves: tabuleiro de 9 colunas (com a moldura) na largura toda da tela; pela altura se não couber.
                var fitted = RoyalAves.Gameplay.BoardFit.PortraitSize(mainCamera, LevelManager.THIS.field, topRectTransform, transform2);
                if (fitted > 0f) maxLength = fitted;
                if (scroll) maxLength = Mathf.Clamp(maxLength, 3, 5);
                cameraParameters.size = Mathf.Clamp(maxLength, 3, maxLength);

                var offsetPosition = (Vector2)mainCamera.ScreenToWorldPoint(centerRect.center) -
                                     (Vector2)mainCamera.ScreenToWorldPoint(new Vector2(Screen.width / 2f,
                                         Screen.height / 2f));
                cameraParameters.position = LevelManager.THIS.field.GetPosition() + offsetPosition - offsetFieldPosition;
            }
            return cameraParameters;
        }

        // O zoom segue sempre um tabuleiro de 9x9: fases menores (7x7, 4x4...) mantêm o mesmo tamanho de casa e peça
        // na tela e ficam centralizadas; fases maiores que 9 ainda dão zoom out para caber.
        // GetFieldRect mede de centro a centro, por isso (9 - 1) intervalos.
        public const int ReferenceCells = 9;

        static Rect ReferenceFieldRect(Rect actual)
        {
            var field = LevelManager.THIS.field;
            if (field == null || field.fieldData.scrollLevel) return actual;
            var size = new Vector2(Mathf.Max(actual.width, (ReferenceCells - 1) * field.squareWidth),
                                   Mathf.Max(actual.height, (ReferenceCells - 1) * field.squareHeight));
            return new Rect(actual.center - size / 2f, size);
        }

        public Vector2 GetCenterOffset()
        {
            return mainCamera.ScreenToWorldPoint(new Vector2(Screen.width / 2f, Screen.height / 2f)) -
                   GetCenter();
        }

        IEnumerator SmoothZooming(float size)
        {
            if (latestSize == size) yield break;
            var firstSize = mainCamera.orthographicSize;
            var destSize = size;
            latestSize = size;
            var time = 0f;
            while (mainCamera.orthographicSize != destSize)
            {
                mainCamera.orthographicSize = Mathf.Lerp(firstSize, latestSize, time);
                time += 10f * Time.deltaTime;
                yield return new WaitForEndOfFrame();
            }
            var cameraParameters = GetCameraParameters();
            mainCamera.transform.position = cameraParameters.position;
        }

        public static Rect RectTransformToWorldSpace(RectTransform transform)
        {
            if (transform != null)
            {
                var size = Vector2.Scale(transform.rect.size, transform.lossyScale);
                var rect = new Rect(transform.position.x, Screen.height - transform.position.y, size.x, size.y);
                rect.x -= (transform.pivot.x * size.x);
                rect.y -= ((1.0f - transform.pivot.y) * size.y);
                return rect;
            }

            return new Rect();
        }

        public Rect GetWorldRect(RectTransform uiElement)
        {
            var worldCorners = new Vector3[4];
            uiElement.GetWorldCorners(worldCorners);
            for (var i = 0; i < 4; i++)
            {
                worldCorners[i] =
                    RectTransformUtility.WorldToScreenPoint(mainCamera,
                        worldCorners[i]); //mainCamera.WorldToViewportPoint(worldCorners[i]);
                worldCorners[i] = new Vector3(worldCorners[i].x, Screen.height - worldCorners[i].y, worldCorners[i].z);
            }

            var result = new Rect(
                worldCorners[0].x,
                worldCorners[1].y,
                worldCorners[2].x - worldCorners[0].x,
                Mathf.Abs(worldCorners[3].y - worldCorners[1].y));
            return result;
        }
    }
}
