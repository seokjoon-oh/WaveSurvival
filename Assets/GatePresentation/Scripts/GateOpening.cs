using UnityEngine;
using UnityEngine.SceneManagement;
[RequireComponent(typeof(AudioSource))]
public class GateOpening : MonoBehaviour
{
	public Texture2D storyboard;
	public Font koreanFont;
	public AudioClip openingMusic;
	public string gameScene = "SampleScene";
	const float Beat = 5f;
	float t; bool leaving; AudioSource music;
	readonly string[] captions =
	{
		"그날 밤, 성문이 열렸다.\n성채를 지키던 수호자들이 우리를 공격하기 시작했다.",
		"모두가 떠난 성벽에, 기사 한 명이 남았다.\n그는 마지막 포탑을 다시 가동했다.",
		"성문 너머에서 거대한 발소리가 울렸다.\n이제, 마지막 방어가 시작된다."
	};
	void Start() { Time.timeScale = 1; music = GetComponent<AudioSource>(); music.playOnAwake = false; music.loop = false; music.spatialBlend = 0; music.clip = openingMusic; if (openingMusic) music.Play(); }
	void Update() { t += Time.unscaledDeltaTime; if (music) music.volume = .7f * Mathf.Clamp01((Beat * 3 - t) / 1.2f); if (t >= Beat * 3 || Input.GetKeyDown(KeyCode.Space)) Go(); }
	void Go() { if (leaving) return; leaving = true; if (!Application.CanStreamedLevelBeLoaded(gameScene)) { Debug.LogError("Opening: Add " + gameScene + " to the build scene list."); return; } SceneManager.LoadScene(gameScene); }
	void Box(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); }
	void Label(Rect r, string s, int size, Color color) { var style = new GUIStyle(GUI.skin.label) { fontSize = size, font = koreanFont, alignment = TextAnchor.MiddleLeft }; style.normal.textColor = color; GUI.color = Color.white; GUI.Label(r, s, style); }
	void OnGUI()
	{
		var old = GUI.color;
		int i = Mathf.Clamp((int)(t / Beat), 0, 2);
		float u = Mathf.Clamp01(t / Beat - i), w = Screen.width, h = Screen.height;
		if (storyboard)
		{
			float imageAspect = storyboard.width / (3f * storyboard.height), screenAspect = w / h;
			float uw = Mathf.Min(1, screenAspect / imageAspect) * (1 - .025f * u);
			float vh = Mathf.Min(1, imageAspect / screenAspect) * (1 - .025f * u);
			GUI.color = Color.white;
			float focusY = (i == 2) ? 0.95f : 0.53f;
			GUI.DrawTextureWithTexCoords(
				new Rect(0, 0, w, h),
				storyboard,
				new Rect((i + (1 - uw) / 2f) / 3f, (1 - vh) * focusY, uw / 3f, vh)
			);
		}
		Box(new Rect(0, h * .79f, w, h * .21f), new Color(0, 0, 0, .68f));
		var sty = new GUIStyle(GUI.skin.label) { font = koreanFont, alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Max(14, Mathf.RoundToInt(h * .038f)) };
		GUI.color = Color.white; sty.normal.textColor = Color.white;
		GUI.Label(new Rect(0, h * .81f, w, h * .15f), captions[i], sty);
		Box(new Rect(0, 0, w, h), new Color(0, 0, 0, 1 - Mathf.Clamp01(Mathf.Min(u, 1 - u) * 14)));
		GUI.color = old;
	}
}
