using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Web;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public class NetworkConnection : IDisposable
    {
        private string _networkName;
        private bool _connected;

        public NetworkConnection(string networkName, NetworkCredential credentials)
        {
            _networkName = networkName;
            _connected = Connect(networkName, credentials);
        }

        public void Dispose()
        {
            Disconnect();
        }

        [DllImport("mpr.dll")]
        private static extern int WNetAddConnection2(NETRESOURCE netResource, string password, string username, int flags);

        [DllImport("mpr.dll")]
        private static extern int WNetCancelConnection2(string name, int flags, bool force);

        private bool Connect(string networkName, NetworkCredential credentials)
        {
            networkName = "\\\\itrp-fs-01\\MEDIA\\- WATERMARK -";

            NETRESOURCE netResource = new NETRESOURCE
            {
                Scope = ResourceScope.GlobalNetwork,
                ResourceType = ResourceType.Disk,
                DisplayType = ResourceDisplaytype.Share,
                RemoteName = networkName
            };
            credentials.Domain= string.IsNullOrEmpty(credentials.Domain)?"EU":credentials.Domain;
            string username = string.IsNullOrEmpty(credentials.Domain)
                ? credentials.UserName
                : $"{credentials.Domain}\\{credentials.UserName}";

            int result = WNetAddConnection2(
                netResource,
                credentials.Password,
                username,
                0);

            if (result != 0)
            {
                throw new Win32Exception(result);
            }

            return true;
        }

        private void Disconnect()
        {
            if (_connected && !string.IsNullOrEmpty(_networkName))
            {
                WNetCancelConnection2(_networkName, 0, true);
                _connected = false;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private class NETRESOURCE
        {
            public ResourceScope Scope;
            public ResourceType ResourceType;
            public ResourceDisplaytype DisplayType;
            public int Usage;
            public string LocalName;
            public string RemoteName;
            public string Comment;
            public string Provider;
        }

        private enum ResourceScope : int
        {
            Connected = 1,
            GlobalNetwork,
            Remembered,
            Recent,
            Context
        }

        private enum ResourceType : int
        {
            Any = 0,
            Disk = 1,
            Print = 2,
            Reserved = 8,
        }

        private enum ResourceDisplaytype : int
        {
            Generic = 0x0,
            Domain = 0x01,
            Server = 0x02,
            Share = 0x03,
            File = 0x04,
            Group = 0x05,
            Network = 0x06,
            Root = 0x07,
            Shareadmin = 0x08,
            Directory = 0x09,
            Tree = 0x0a,
            Ndscontainer = 0x0b
        }
    }
}