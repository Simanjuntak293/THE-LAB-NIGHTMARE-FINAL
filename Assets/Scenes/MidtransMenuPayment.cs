using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using TMPro;

public class MidtransMenuPayment : MonoBehaviour
{
    [Header("Konfigurasi Midtrans Sandbox")]
    [SerializeField] private string sandboxServerKey = "SB-Mid-server-Gbt32HBjPGOm_GQt2~VBMWGn";
    [SerializeField] private int hargaGame = 15000;
    [SerializeField] private string namaItem = "The Lab Nightmare - Full Access";

    [Header("Referensi UI Menu Awal")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button tombolBayar;
    [SerializeField] private Button tombolCekStatus;
    [SerializeField] private GameObject panelTerkunci; // Opsional: panel/objek yang disembunyikan setelah bayar

    private string lastOrderId = "";

    private const string SNAP_URL = "https://app.sandbox.midtrans.com/snap/v1/transactions";
    private const string STATUS_URL_TEMPLATE = "https://api.sandbox.midtrans.com/v2/{0}/status";
    private const string PREF_KEY_UNLOCKED = "IsPremiumUnlocked";

    private void Start()
    {
        if (tombolCekStatus != null)
            tombolCekStatus.interactable = false;

        if (PlayerPrefs.GetInt(PREF_KEY_UNLOCKED, 0) == 1)
        {
            BukaAksesGame();
        }
        else
        {
            UpdateStatus("Status: Belum dibayar");
        }
    }

    // Hubungkan ke OnClick() tombol Bayar / Beli
    [ContextMenu("Test - Mulai Pembayaran")]
    public void MulaiPembayaran()
    {
        string cleanKey = sandboxServerKey.Trim();
        if (string.IsNullOrEmpty(cleanKey))
        {
            UpdateStatus("Sandbox Server Key belum diisi!");
            return;
        }

        StartCoroutine(BuatTransaksiSnap(cleanKey));
    }

    // Hubungkan ke OnClick() tombol Cek Status Pembayaran
    [ContextMenu("Test - Cek Status Pembayaran")]
    public void CekStatusPembayaran()
    {
        if (string.IsNullOrEmpty(lastOrderId))
        {
            UpdateStatus("Belum ada transaksi. Klik Bayar dulu.");
            return;
        }

        StartCoroutine(CekStatusTransaksi(sandboxServerKey.Trim(), lastOrderId));
    }

    // Berguna untuk reset status bayar saat demo atau uji ulang
    [ContextMenu("Test - Reset Status Bayar")]
    public void ResetStatusPembayaran()
    {
        PlayerPrefs.DeleteKey(PREF_KEY_UNLOCKED);
        PlayerPrefs.Save();
        lastOrderId = "";

        if (panelTerkunci != null) panelTerkunci.SetActive(true);
        if (tombolBayar != null)
        {
            tombolBayar.gameObject.SetActive(true);
            tombolBayar.interactable = true;
        }
        if (tombolCekStatus != null)
        {
            tombolCekStatus.gameObject.SetActive(true);
            tombolCekStatus.interactable = false;
        }

        UpdateStatus("Status pembayaran direset.");
    }

    private IEnumerator BuatTransaksiSnap(string serverKey)
    {
        UpdateStatus("Menghubungkan ke Midtrans Sandbox...");
        if (tombolBayar != null) tombolBayar.interactable = false;

        lastOrderId = "TLN-" + DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        string safeItemName = string.IsNullOrEmpty(namaItem)
            ? "Game Access"
            : (namaItem.Length > 50 ? namaItem.Substring(0, 50) : namaItem);

        MidtransRequest payload = new MidtransRequest
        {
            transaction_details = new TransactionDetails
            {
                order_id = lastOrderId,
                gross_amount = hargaGame
            },
            item_details = new ItemDetail[]
            {
                new ItemDetail
                {
                    id = "TLN-01",
                    price = hargaGame,
                    quantity = 1,
                    name = safeItemName
                }
            },
            customer_details = new CustomerDetails
            {
                first_name = "Player",
                email = "player@example.com"
            }
        };

        string jsonBody = JsonUtility.ToJson(payload);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        using (UnityWebRequest req = new UnityWebRequest(SNAP_URL, "POST"))
        {
            req.uploadHandler = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();

            string auth = Convert.ToBase64String(Encoding.UTF8.GetBytes(serverKey + ":"));
            req.SetRequestHeader("Authorization", "Basic " + auth);
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Accept", "application/json");

            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                MidtransSnapResponse res = JsonUtility.FromJson<MidtransSnapResponse>(req.downloadHandler.text);

                if (!string.IsNullOrEmpty(res.redirect_url))
                {
                    UpdateStatus("Halaman bayar dibuka. Selesaikan lalu klik Cek Status.");
                    Application.OpenURL(res.redirect_url);

                    if (tombolCekStatus != null) tombolCekStatus.interactable = true;
                }
                else
                {
                    UpdateStatus("Gagal mendapatkan link pembayaran.");
                }
            }
            else
            {
                Debug.LogError($"[Midtrans Error {req.responseCode}] {req.error} | {req.downloadHandler.text}");
                UpdateStatus($"Gagal membuat transaksi (Error {req.responseCode}). Cek Console.");
            }
        }

        if (tombolBayar != null) tombolBayar.interactable = true;
    }

    private IEnumerator CekStatusTransaksi(string serverKey, string orderId)
    {
        UpdateStatus("Mengecek status transaksi...");
        string url = string.Format(STATUS_URL_TEMPLATE, orderId);

        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            string auth = Convert.ToBase64String(Encoding.UTF8.GetBytes(serverKey + ":"));
            req.SetRequestHeader("Authorization", "Basic " + auth);
            req.SetRequestHeader("Accept", "application/json");

            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                MidtransStatusResponse statusRes = JsonUtility.FromJson<MidtransStatusResponse>(req.downloadHandler.text);

                if (statusRes.transaction_status == "settlement" || statusRes.transaction_status == "capture")
                {
                    PlayerPrefs.SetInt(PREF_KEY_UNLOCKED, 1);
                    PlayerPrefs.Save();
                    BukaAksesGame();
                }
                else if (statusRes.transaction_status == "pending")
                {
                    UpdateStatus("Status masih PENDING. Bayar dulu di Midtrans Simulator.");
                }
                else if (statusRes.transaction_status == "expire" || statusRes.transaction_status == "cancel" || statusRes.transaction_status == "deny")
                {
                    UpdateStatus("Transaksi gagal/dibatalkan (" + statusRes.transaction_status + ").");
                }
                else
                {
                    UpdateStatus("Status transaksi: " + statusRes.transaction_status);
                }
            }
            else
            {
                Debug.LogError($"[Midtrans Status Error {req.responseCode}] {req.error} | {req.downloadHandler.text}");
                UpdateStatus("Pembayaran belum dipilih/diproses di halaman Midtrans.");
            }
        }
    }

    private void BukaAksesGame()
    {
        UpdateStatus("Pembayaran berhasil! Akses penuh terbuka.");
        if (panelTerkunci != null) panelTerkunci.SetActive(false);
        if (tombolBayar != null) tombolBayar.gameObject.SetActive(false);
        if (tombolCekStatus != null) tombolCekStatus.gameObject.SetActive(false);
    }

    private void UpdateStatus(string pesan)
    {
        if (statusText != null) statusText.text = pesan;
        Debug.Log("[Midtrans] " + pesan);
    }
}

[Serializable]
public class TransactionDetails
{
    public string order_id;
    public int gross_amount;
}

[Serializable]
public class ItemDetail
{
    public string id;
    public int price;
    public int quantity;
    public string name;
}

[Serializable]
public class CustomerDetails
{
    public string first_name;
    public string email;
}

[Serializable]
public class MidtransRequest
{
    public TransactionDetails transaction_details;
    public ItemDetail[] item_details;
    public CustomerDetails customer_details;
}

[Serializable]
public class MidtransSnapResponse
{
    public string token;
    public string redirect_url;
}

[Serializable]
public class MidtransStatusResponse
{
    public string transaction_status;
    public string status_code;
}