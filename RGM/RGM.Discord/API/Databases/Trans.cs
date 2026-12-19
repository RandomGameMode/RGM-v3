using System.Collections.Generic;
using InventorySystem.Items;
using PlayerRoles;

namespace RGM.Discord.API.Databases
{
    public class Trans
    {
          public static Dictionary<RoleTypeId, string> Role = new Dictionary<RoleTypeId, string>()
  {
    {
      (RoleTypeId)(-1),
      "알 수 없음"
    },
    {
      (RoleTypeId) 24,
      "손상됨"
    },
    {
      (RoleTypeId) 5,
      "SCP-049"
    },
    {
      (RoleTypeId) 10,
      "SCP-049-2"
    },
    {
      (RoleTypeId) 7,
      "SCP-079"
    },
    {
      (RoleTypeId) 9,
      "SCP-096"
    },
    {
      (RoleTypeId) 3,
      "SCP-106"
    },
    {
      (RoleTypeId) 0,
      "SCP-173"
    },
    {
      (RoleTypeId) 16 /*0x10*/,
      "SCP-939"
    },
    {
      (RoleTypeId) 23,
      "SCP-3114"
    },
    {
      (RoleTypeId) 1,
      "D계급"
    },
    {
      (RoleTypeId) 6,
      "과학자"
    },
    {
      (RoleTypeId) 15,
      "시설 경비"
    },
    {
      (RoleTypeId) 8,
      "반란 징집병"
    },
    {
      (RoleTypeId) 19,
      "반란 약탈자"
    },
    {
      (RoleTypeId) 20,
      "반란 압제자"
    },
    {
      (RoleTypeId) 18,
      "반란 소총수"
    },
    {
      (RoleTypeId) 12,
      "구미호 대위"
    },
    {
      (RoleTypeId) 13,
      "구미호 이등병"
    },
    {
      (RoleTypeId) 11,
      "구미호 병장"
    },
    {
      (RoleTypeId) 4,
      "구미호 상등병"
    },
    {
      (RoleTypeId) 2,
      "관전자"
    },
    {
      (RoleTypeId) 14,
      "튜토리얼"
    },
    {
      (RoleTypeId) 21,
      "오버워치"
    },
    {
      (RoleTypeId) 22,
      "필름메이커"
    },
    {
      (RoleTypeId) 25,
      "플라밍고"
    },
    {
      (RoleTypeId) 26,
      "알파 플라밍고"
    },
    {
      (RoleTypeId) 27,
      "좀비 플라밍고"
    },
    {
      (RoleTypeId) 28,
      "구미호 플라밍고"
    },
    {
      (RoleTypeId) 29,
      "반란 플라밍고"
    }
  };

  public static Dictionary<ItemType, string> Item { get; set; } = new Dictionary<ItemType, string>()
  {
    {
      (ItemType)(-1),
      "알 수 없음"
    },
    {
      (ItemType) 53,
      "A7"
    },
    {
      (ItemType) 40,
      "AK"
    },
    {
      (ItemType) 30,
      "COM-18"
    },
    {
      (ItemType) 13,
      "COM-15"
    },
    {
      (ItemType) 48 /*0x30*/,
      "COM-45"
    },
    {
      (ItemType) 21,
      "CROSSVEC"
    },
    {
      (ItemType) 20,
      "MTF-E11-SR"
    },
    {
      (ItemType) 52,
      "FR-MG-0"
    },
    {
      (ItemType) 23,
      "FPS-9"
    },
    {
      (ItemType) 24,
      "LOGICER"
    },
    {
      (ItemType) 39,
      ".44 REVOLVER"
    },
    {
      (ItemType) 41,
      "SHOTGUN"
    },
    {
      (ItemType) 33,
      "아드레날린"
    },
    {
      (ItemType) 19,
      "탄약 12 게이지"
    },
    {
      (ItemType) 27,
      "탄약 44"
    },
    {
      (ItemType) 22,
      "탄약 556x45"
    },
    {
      (ItemType) 28,
      "탄약 762x39"
    },
    {
      (ItemType) 29,
      "탄약 9x19"
    },
    {
      (ItemType) 36,
      "경량 방탄복"
    },
    {
      (ItemType) 37,
      "전투 방탄복"
    },
    {
      (ItemType) 38,
      "고강도 방탄복"
    },
    {
      (ItemType) 35,
      "동전"
    },
    {
      (ItemType) 15,
      "손전등"
    },
    {
      (ItemType) 26,
      "섬광탄"
    },
    {
      (ItemType) 25,
      "고폭 수류탄"
    },
    {
      (ItemType) 50,
      "제일버드"
    },
    {
      (ItemType) 10,
      "혼돈의 반란 접속 장치"
    },
    {
      (ItemType) 6,
      "격리 정비사 키카드"
    },
    {
      (ItemType) 9,
      "시설 관리자 키카드"
    },
    {
      (ItemType) 4,
      "경비 키카드"
    },
    {
      (ItemType) 0,
      "잡역부 키카드"
    },
    {
      (ItemType) 8,
      "구미호 대위 키카드"
    },
    {
      (ItemType) 7,
      "구미호 대원 키카드"
    },
    {
      (ItemType) 5,
      "구미호 이등병 키카드"
    },
    {
      (ItemType) 11,
      "O5-등급 키카드"
    },
    {
      (ItemType) 2,
      "연구 감독관 키카드"
    },
    {
      (ItemType) 1,
      "과학자 키카드"
    },
    {
      (ItemType) 3,
      "구역 관리자 키카드"
    },
    {
      (ItemType) 54,
      "랜턴"
    },
    {
      (ItemType) 14,
      "구급 상자"
    },
    {
      (ItemType) 16 /*0x10*/,
      "마이크로 H.I.D"
    },
    {
      (ItemType) 34,
      "진통제"
    },
    {
      (ItemType) 47,
      "3-X 입자 분열기"
    },
    {
      (ItemType) 12,
      "무전기"
    },
    {
      (ItemType) 45,
      "SCP-244b"
    },
    {
      (ItemType) 31 /*0x1F*/,
      "SCP-018"
    },
    {
      (ItemType) 49,
      "SCP-1576"
    },
    {
      (ItemType) 46,
      "SCP-1853"
    },
    {
      (ItemType) 18,
      "SCP-207"
    },
    {
      (ItemType) 43,
      "SCP-2176"
    },
    {
      (ItemType) 44,
      "SCP-244a"
    },
    {
      (ItemType) 32 /*0x20*/,
      "SCP-268"
    },
    {
      (ItemType) 42,
      "SCP-330"
    },
    {
      (ItemType) 17,
      "SCP-500"
    },
    {
      (ItemType) 51,
      "SCP-207?"
    },
    {
      (ItemType) 55,
      "SCP-1344"
    },
    {
      (ItemType) 56,
      "눈덩이"
    },
    {
      (ItemType) 57,
      "석탄"
    },
    {
      (ItemType) 58,
      "석탄?"
    },
    {
      (ItemType) 59,
      "카세트 플레이어?"
    },
    {
      (ItemType) 61,
      "지상 출입 허가증"
    },
    {
      (ItemType) 62,
      "SCP-127"
    },
    {
      (ItemType) 67,
      "마시멜로우"
    },
    {
      (ItemType) 68,
      "SCP-1509"
    },
    {
      (ItemType) 69,
      "SCP-021-J"
    }
  };
    }
}