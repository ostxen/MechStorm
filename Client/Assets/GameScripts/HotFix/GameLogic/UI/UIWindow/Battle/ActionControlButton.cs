using TMPro;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using TEngine;

namespace GameLogic
{
	public partial class ActionControlButton
	{
		#region 事件

		private async partial UniTaskVoid OnClickConfirmBtn()
		{
			await UniTask.Yield();
		}

		#endregion
	}
}
