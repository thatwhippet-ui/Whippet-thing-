using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

/// <summary>
/// Sends VRChat OSC tracker position and rotation messages.
/// VRChat's default OSC receive port is UDP 9000.
/// Tracker IDs: 1=hip, 3=left foot, 4=right foot.
/// </summary>
public class OscTrackerSender : MonoBehaviour
{
    [Header("Destination")]
    public string destinationAddress = "127.0.0.1";
    public int destinationPort = 9000;
    public bool sendEnabled = false;

    [Header("Tracker transforms")]
    public Transform hip;
    public Transform leftFoot;
    public Transform rightFoot;
    public Transform head;

    [Header("Rate")]
    [Range(10, 90)] public int sendRate = 30;

    private UdpClient client;
    private IPEndPoint endpoint;
    private float nextSendTime;

    private void OnEnable()
    {
        try
        {
            client = new UdpClient();
            endpoint = new IPEndPoint(IPAddress.Parse(destinationAddress), destinationPort);
        }
        catch (Exception e)
        {
            Debug.LogError("QuestLegTracker OSC setup failed: " + e.Message);
            sendEnabled = false;
        }
    }

    private void Update()
    {
        if (!sendEnabled || client == null || Time.unscaledTime < nextSendTime) return;
        nextSendTime = Time.unscaledTime + 1f / Mathf.Max(1, sendRate);

        try
        {
            // VRChat OSC tracker IDs: 1 hip, 3 left foot, 4 right foot.
            SendTransform(1, hip);
            SendTransform(3, leftFoot);
            SendTransform(4, rightFoot);

            // Head data helps VRChat align the sender's tracking space.
            if (head != null)
            {
                SendVector("/tracking/trackers/head/position", head.position);
                SendVector("/tracking/trackers/head/rotation", head.rotation.eulerAngles);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("QuestLegTracker OSC send failed: " + e.Message);
        }
    }

    private void SendTransform(int trackerId, Transform target)
    {
        if (target == null) return;
        SendVector("/tracking/trackers/" + trackerId + "/position", target.position);
        SendVector("/tracking/trackers/" + trackerId + "/rotation", target.rotation.eulerAngles);
    }

    private void SendVector(string address, Vector3 value)
    {
        byte[] packet = BuildOscMessage(address, value);
        client.Send(packet, packet.Length, endpoint);
    }

    private static byte[] BuildOscMessage(string address, Vector3 v)
    {
        // OSC 1.0: address string, type-tag string ",fff", then 3 big-endian floats.
        byte[] a = OscString(address);
        byte[] tags = OscString(",fff");
        byte[] data = new byte[12];
        WriteFloat(data, 0, v.x);
        WriteFloat(data, 4, v.y);
        WriteFloat(data, 8, v.z);

        byte[] packet = new byte[a.Length + tags.Length + data.Length];
        Buffer.BlockCopy(a, 0, packet, 0, a.Length);
        Buffer.BlockCopy(tags, 0, packet, a.Length, tags.Length);
        Buffer.BlockCopy(data, 0, packet, a.Length + tags.Length, data.Length);
        return packet;
    }

    private static byte[] OscString(string value)
    {
        byte[] raw = Encoding.UTF8.GetBytes(value);
        int length = ((raw.Length + 1 + 3) / 4) * 4;
        byte[] result = new byte[length];
        Buffer.BlockCopy(raw, 0, result, 0, raw.Length);
        return result;
    }

    private static void WriteFloat(byte[] buffer, int offset, float value)
    {
        byte[] bytes = BitConverter.GetBytes(value);
        if (BitConverter.IsLittleEndian) Array.Reverse(bytes);
        Buffer.BlockCopy(bytes, 0, buffer, offset, 4);
    }

    private void OnDisable()
    {
        if (client != null)
        {
            client.Close();
            client = null;
        }
    }
}
