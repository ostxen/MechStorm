using TMPro;
using TEngine;

namespace GameLogic
{
	/// <summary>行动顺序中的一名机兵。</summary>
	public sealed class BattleActionSequenceItem : UIWidget
	{
		/// <summary>行动序号。</summary>
		private TextMeshProUGUI _sequenceNumber;
		/// <summary>驾驶员首字。</summary>
		private TextMeshProUGUI _pilotInitial;
		/// <summary>驾驶员姓名。</summary>
		private TextMeshProUGUI _pilotName;

		/// <summary>绑定行动顺序条目。</summary>
		protected override void BindMemberProperty()
		{
			_sequenceNumber = FindChildComponent<TextMeshProUGUI>("SequenceNumber");
			_pilotInitial = FindChildComponent<TextMeshProUGUI>("PliotSlot/PilotInitial");
			_pilotName = FindChildComponent<TextMeshProUGUI>("PilotName");
		}

		/// <summary>显示序号和驾驶员。</summary>
		public void SetData(int order, string pilotName)
		{
			_sequenceNumber.text = order.ToString();
			_pilotInitial.text = pilotName.Substring(0, 1);
			_pilotName.text = pilotName;
		}
	}
}
