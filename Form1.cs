using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;

namespace WindowsFormsApp2
{
    public partial class Form1 : Form
    {
        // ===== Khai báo =====
        double[,] A;
        double[,] B;
        double[,] C;
        int N; // số hàng/cột ma trận

        int[] stateLst = new int[20];           // trạng thái thread con
        TimeSpan[] dateLst = new TimeSpan[20];  // thời gian chạy thread con

        ProcessPriorityClass myPrio = ProcessPriorityClass.Normal;
        Process MyProc;

        ThreadPriority[] tPrio = new ThreadPriority[] {
            ThreadPriority.Lowest, ThreadPriority.BelowNormal, ThreadPriority.Normal,
            ThreadPriority.AboveNormal, ThreadPriority.Highest
        };

        // Đối tượng tham số truyền cho thread con
        class Params
        {
            public Thread t; // quản lý thread
            public int sr;   // start row (inclusive)
            public int er;   // end row (exclusive)
            public int id;   // chỉ số thread
            public Params(Thread t, int s, int e, int i) { this.t = t; sr = s; er = e; id = i; }
        }

        public Form1()
        {
            InitializeComponent();

            // thêm vào các lệnh khởi tạo sau đây
            if (lbKetqua != null) lbKetqua.Items.Clear();

            // khởi tạo các ma trận A, B, C
            N = 200; // Để test nhanh; khi ổn có thể tăng 1000 như yêu cầu
            A = new double[N, N];
            B = new double[N, N];
            C = new double[N, N];

            for (int h = 0; h < N; h++)
                for (int c = 0; c < N; c++)
                    A[h, c] = B[h, c] = c;
        }

        // ===== Hàm tính tích theo dải hàng =====
        void TinhTich(object obj)
        {
            DateTime t1 = DateTime.Now;
            Params p = (Params)obj;

            for (int h = p.sr; h < p.er; h++)
            {
                for (int c = 0; c < N; c++)
                {
                    double s = 0;
                    for (int k = 0; k < N; k++)
                        s += A[h, k] * B[k, c];
                    C[h, c] = s;
                }
            }

            // ghi nhận đã hoàn thành nhiệm vụ + thời gian
            stateLst[p.id] = 1;
            dateLst[p.id] = DateTime.Now.Subtract(t1);
        }

        private void btnNhanh_Click(object sender, EventArgs e)
        {
            // Nút "nhanh" → ưu tiên cao
            // Nếu máy không cho RealTime, có thể đổi thành High
            myPrio = ProcessPriorityClass.RealTime;
            lbKetqua?.Items.Add("Đã chọn quyền ưu tiên: RealTime");
        }

        private void btnCham_Click(object sender, EventArgs e)
        {
            // Nút "chậm" → ưu tiên thấp
            myPrio = ProcessPriorityClass.BelowNormal;
            lbKetqua?.Items.Add("Đã chọn quyền ưu tiên: BelowNormal");
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            // xác định đối tượng quản lý process hiện hành
            MyProc = Process.GetCurrentProcess();
            // thay đổi quyền ưu tiên theo yêu cầu người dùng
            MyProc.PriorityClass = myPrio;

            // xác định số thread tham gia tính tích 2 ma trận
            int cnt;
            if (!int.TryParse(txtThreads.Text, out cnt) || cnt < 1) cnt = 1;
            if (cnt > 20) cnt = 20;

            // ghi nhận thời điểm bắt đầu tính tích
            DateTime t1 = DateTime.Now;

            if (cnt == 1)
            {
                // dùng thuật giải tuần tự
                TinhTich(new Params(null, 0, N, 0));
            }
            else // dùng thuật giải song song gồm cnt-1 thread con và 1 thread chính
            {
                for (int i = 0; i < cnt - 1; i++)
                {
                    stateLst[i] = 0; // thread i chưa xong

                    // tạo thread mới để chạy hàm TinhTich
                    Thread t = new Thread(new ParameterizedThreadStart(TinhTich));
                    // thiết lập quyền ưu tiên cho thread i
                    t.Priority = tPrio[i % 5];
                    // hiển thị độ ưu tiên của thread i
                    lbKetqua.Items.Add(
                        string.Format("Thread {0} co do uu tien = {1}", i, t.Priority.ToString()));
                    // kích hoạt thread i chạy và truyền tham số
                    int sr = i * N / cnt;
                    int er = (i + 1) * N / cnt;
                    t.Start(new Params(t, sr, er, i));
                }

                // Thread cha tính phần còn lại
                TinhTich(new Params(null, (cnt - 1) * N / cnt, N, cnt - 1));

                // chờ đợi các thread con hoàn thành
                for (int i = 0; i < cnt - 1; i++)
                    while (stateLst[i] == 0) { Application.DoEvents(); } // tránh đơ UI
            }

            // ghi nhận thời điểm kết thúc tính tích
            DateTime t2 = DateTime.Now;

            // hiển thị độ ưu tiên hiện hành của chương trình
            lbKetqua.Items.Add("Ung dung da chay voi quyen " + myPrio.ToString());

            // hiển thị thời gian tính của từng thread con
            for (int i = 0; i < Math.Max(0, cnt - 1); i++)
            {
                TimeSpan diff = dateLst[i];
                lbKetqua.Items.Add(string.Format(
                    "Thread {0} chay ton {1:D2} phut {2:D2} giay {3:D3} ms",
                    i, diff.Minutes, diff.Seconds, diff.Milliseconds));
            }

            // hiển thị thời gian tổng cộng để tính tích
            TimeSpan total = t2.Subtract(t1);
            lbKetqua.Items.Add(string.Format(
                "{0} threads ==> Thoi gian chay la {1:D2} phut {2:D2} giay {3:D3} ms",
                cnt, total.Minutes, total.Seconds, total.Milliseconds));
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void lbKetqua_SelectedIndexChanged(object sender, EventArgs e)
        {

        }
    }
}
