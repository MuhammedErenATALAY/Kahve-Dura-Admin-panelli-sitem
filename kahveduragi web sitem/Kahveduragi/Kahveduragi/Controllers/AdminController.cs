using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using Microsoft.AspNetCore.Http;
using System.Dynamic;

namespace WebApplication1.Controllers
{
    public class AdminController : Controller
    {
        private readonly IConfiguration _conf;
        public AdminController(IConfiguration conf) { _conf = conf; }

        private string GetConn() => _conf.GetConnectionString("DefaultConnection");
        private string UploadFile(IFormFile file)
        {
            if (file == null || file.Length == 0) return null;
            string folderPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/resimler");
            if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

            string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
            string path = Path.Combine(folderPath, fileName);

            using (var stream = new FileStream(path, FileMode.Create)) { file.CopyTo(stream); }
            return "/resimler/" + fileName;
        }
        [Route("Admin/adminpanelgiris")]
        [Route("Home/Index/Admin/adminpanelgiris")]
        [Route("Home/Hakkimizda/Admin/adminpanelgiris")]
        [Route("Home/Iletisim/Admin/adminpanelgiris")]
        public IActionResult adminpanelgiris() => View();

        [HttpPost]
        public IActionResult LoginCheck(string email, string password)
        {
            using (SqlConnection conn = new SqlConnection(GetConn()))
            {
                string sql = "SELECT * FROM Users WHERE Email = @e AND Password = @p";
                SqlCommand cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@e", email ?? "");
                cmd.Parameters.AddWithValue("@p", password ?? "");
                conn.Open();
                if (cmd.ExecuteScalar() != null) return RedirectToAction("adminpanelanasayfa");
            }
            return RedirectToAction("adminpanelgiris");
        }

        public IActionResult adminpanelanasayfa()
        {
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(GetConn()))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("SELECT TOP 1 * FROM SiteSettings", conn);
                dt.Load(cmd.ExecuteReader());
            }
            if (dt.Rows.Count == 0)
            {
                DataTable emptyDt = new DataTable();
                string[] cols = { "LogoPath", "SliderImagePath", "SliderText", "Slogan1H3", "Slogan1P", "Slogan2H3", "Slogan2P", "Slogan3H3", "Slogan3P", "FAQ1S", "FAQ1P", "FAQ2S", "FAQ2P", "FAQ3S", "FAQ3P", "FAQ4S", "FAQ4P", "FooterH2", "FooterP", "NewsH5", "NewsP" };
                foreach (var c in cols) emptyDt.Columns.Add(c);
                DataRow dr = emptyDt.NewRow();
                foreach (DataColumn col in emptyDt.Columns) dr[col.ColumnName] = "";
                return View(dr);
            }
            return View(dt.Rows[0]);
        }

        [HttpPost]
        public IActionResult UpdateSection(IFormCollection fc, IFormFile LogoFile, IFormFile SliderImagePath)
        {
            using (SqlConnection conn = new SqlConnection(GetConn()))
            {
                conn.Open();

                SqlCommand countCmd = new SqlCommand("SELECT COUNT(*) FROM SiteSettings", conn);
                if (Convert.ToInt32(countCmd.ExecuteScalar()) == 0)
                {
                    SqlCommand initCmd = new SqlCommand("INSERT INTO SiteSettings (LogoPath, SliderImagePath) VALUES ('/resimler/logo.png', '/resimler/anasayfaslider.jpg')", conn);
                    initCmd.ExecuteNonQuery();
                }

                string section = fc["SectionName"];
                SqlCommand cmd = new SqlCommand { Connection = conn };
                string query = "";

                if (section == "Graphics")
                {
                    string logoPath = UploadFile(LogoFile) ?? (fc.ContainsKey("CurrentLogoPath") ? fc["CurrentLogoPath"].ToString() : "/resimler/logo.png");
                    string sliderPath = UploadFile(SliderImagePath) ?? (fc.ContainsKey("CurrentSliderPath") ? fc["CurrentSliderPath"].ToString() : "/resimler/anasayfaslider.jpg");

                    query = "UPDATE SiteSettings SET LogoPath=@p1, SliderImagePath=@p2, SliderText=@p3";
                    cmd.Parameters.AddWithValue("@p1", logoPath);
                    cmd.Parameters.AddWithValue("@p2", sliderPath);
                    cmd.Parameters.AddWithValue("@p3", fc["SliderText"].ToString() ?? "");
                }
                else if (section == "History")
                {
                    query = "UPDATE SiteSettings SET Slogan1H3=@s1h, Slogan1P=@s1p, Slogan2H3=@s2h, Slogan2P=@s2p, Slogan3H3=@s3h, Slogan3P=@s3p";
                    cmd.Parameters.AddWithValue("@s1h", fc["Slogan1H3"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@s1p", fc["Slogan1P"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@s2h", fc["Slogan2H3"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@s2p", fc["Slogan2P"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@s3h", fc["Slogan3H3"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@s3p", fc["Slogan3P"].ToString() ?? "");
                }
                else if (section == "FAQ")
                {
                    query = "UPDATE SiteSettings SET FAQ1S=@f1s, FAQ1P=@f1p, FAQ2S=@f2s, FAQ2P=@f2p, FAQ3S=@f3s, FAQ3P=@f3p, FAQ4S=@f4s, FAQ4P=@f4p";
                    cmd.Parameters.AddWithValue("@f1s", fc["FAQ1S"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@f1p", fc["FAQ1P"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@f2s", fc["FAQ2S"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@f2p", fc["FAQ2P"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@f3s", DBNull.Value);
                    cmd.Parameters.AddWithValue("@f3p", DBNull.Value);
                    cmd.Parameters.AddWithValue("@f4s", DBNull.Value);
                    cmd.Parameters.AddWithValue("@f4p", DBNull.Value);
                }
                else if (section == "Footer")
                {
                    query = "UPDATE SiteSettings SET FooterH2=@f2h, FooterP=@fp, NewsH5=@nh5, NewsP=@np";
                    cmd.Parameters.AddWithValue("@f2h", fc["FooterH2"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@fp", fc["FooterP"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@nh5", fc["NewsH5"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@np", fc["NewsP"].ToString() ?? "");
                }

                if (!string.IsNullOrEmpty(query))
                {
                    cmd.CommandText = query;
                    cmd.ExecuteNonQuery();
                }
            }
            return RedirectToAction("adminpanelanasayfa");
        }

        public IActionResult adminpanelhakkimizda()
        {
            DataTable dtAbout = new DataTable();

            using (SqlConnection conn = new SqlConnection(GetConn()))
            {
                conn.Open();

                SqlCommand cCmd = new SqlCommand("SELECT COUNT(*) FROM AboutSettings", conn);
                if (Convert.ToInt32(cCmd.ExecuteScalar()) == 0)
                {
                    SqlCommand iCmd = new SqlCommand("INSERT INTO AboutSettings (AboutH2, AboutImgPath, Slider1Path) VALUES ('Hakkımızda', '/resimler/about.jpg', '/resimler/about-slider.jpg')", conn);
                    iCmd.ExecuteNonQuery();
                }

                SqlCommand sCmd = new SqlCommand("SELECT COUNT(*) FROM SiteSettings", conn);
                if (Convert.ToInt32(sCmd.ExecuteScalar()) == 0)
                {
                    SqlCommand sInit = new SqlCommand("INSERT INTO SiteSettings (LogoPath, SliderImagePath) VALUES ('/resimler/logo.png', '/resimler/anasayfaslider.jpg')", conn);
                    sInit.ExecuteNonQuery();
                }

                string sqlCombined = "SELECT TOP 1 a.*, s.LogoPath, s.SliderImagePath FROM AboutSettings a CROSS JOIN SiteSettings s";
                SqlCommand cmd = new SqlCommand(sqlCombined, conn);
                dtAbout.Load(cmd.ExecuteReader());
            }

            return View("adminpanelhakkimizda", dtAbout.Rows[0]);
        }

        [HttpPost]
        public IActionResult UpdateAboutSection(IFormCollection fc, IFormFile LogoFile, IFormFile SliderFile, IFormFile AboutImgFile)
        {
            using (SqlConnection conn = new SqlConnection(GetConn()))
            {
                conn.Open();

                string logoPath = UploadFile(LogoFile);
                if (!string.IsNullOrEmpty(logoPath))
                {
                    string sqlLogo = "UPDATE SiteSettings SET LogoPath=@logo";
                    using (SqlCommand cmdLogo = new SqlCommand(sqlLogo, conn))
                    {
                        cmdLogo.Parameters.AddWithValue("@logo", logoPath);
                        cmdLogo.ExecuteNonQuery();
                    }
                }

                string slider1Path = UploadFile(SliderFile) ?? (fc.ContainsKey("CurrentSliderPath") ? fc["CurrentSliderPath"].ToString() : "/resimler/about-slider.jpg");
                string aboutImgPath = UploadFile(AboutImgFile) ?? (fc.ContainsKey("CurrentAboutImgPath") ? fc["CurrentAboutImgPath"].ToString() : "/resimler/about.jpg");

                string sqlAbout = "UPDATE AboutSettings SET Slider1Path=@s1, AboutImgPath=@img, AboutH2=@h2, AboutP1=@p1, AboutP2=@p2, FooterH2=@f1, FooterP=@f2, NewsH5=@n1, NewsP=@n2";

                using (SqlCommand cmdAbout = new SqlCommand(sqlAbout, conn))
                {
                    cmdAbout.Parameters.AddWithValue("@s1", slider1Path);
                    cmdAbout.Parameters.AddWithValue("@img", aboutImgPath);
                    cmdAbout.Parameters.AddWithValue("@h2", fc["AboutH2"].ToString() ?? "");
                    cmdAbout.Parameters.AddWithValue("@p1", fc["AboutP1"].ToString() ?? "");
                    cmdAbout.Parameters.AddWithValue("@p2", fc["AboutP2"].ToString() ?? "");
                    cmdAbout.Parameters.AddWithValue("@f1", fc["FooterH2"].ToString() ?? "");
                    cmdAbout.Parameters.AddWithValue("@f2", fc["FooterP"].ToString() ?? "");
                    cmdAbout.Parameters.AddWithValue("@n1", fc["NewsH5"].ToString() ?? "");
                    cmdAbout.Parameters.AddWithValue("@n2", fc["NewsP"].ToString() ?? "");
                    cmdAbout.ExecuteNonQuery();
                }
            }
            return RedirectToAction("adminpanelhakkimizda");
        }
        public IActionResult adminpaneliletisim()
        {
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(GetConn()))
            {
                conn.Open();

                SqlCommand cCmd = new SqlCommand("SELECT COUNT(*) FROM ContactSettings", conn);
                if (Convert.ToInt32(cCmd.ExecuteScalar()) == 0)
                {
                    SqlCommand iCmd = new SqlCommand("INSERT INTO ContactSettings (HeaderH1) VALUES ('İletişim')", conn);
                    iCmd.ExecuteNonQuery();
                }

                SqlCommand cmd = new SqlCommand("SELECT TOP 1 * FROM ContactSettings", conn);
                dt.Load(cmd.ExecuteReader());
            }
            return View("adminpaneliletisim", dt.Rows[0]);
        }

        [HttpPost]
        public IActionResult UpdateContactSection(IFormCollection fc)
        {
            using (SqlConnection conn = new SqlConnection(GetConn()))
            {
                conn.Open();
                string section = fc["SectionName"];
                SqlCommand cmd = new SqlCommand { Connection = conn };
                string query = "";

                if (section == "Header")
                {
                    query = "UPDATE ContactSettings SET LogoAlt=@p2, HeaderH1=@p3, HeaderP=@p4";
                    cmd.Parameters.AddWithValue("@p2", fc["LogoAlt"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@p3", fc["HeaderH1"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@p4", fc["HeaderP"].ToString() ?? "");
                }
                else if (section == "Form")
                {
                    query = "UPDATE ContactSettings SET FormH2=@h2, Label1=@l1, Placeholder1=@ph1, Label2=@l2, Placeholder2=@ph2, Label3=@l3, Placeholder3=@ph3, Label4=@l4, Placeholder4=@ph4, ButtonText=@btn";
                    cmd.Parameters.AddWithValue("@h2", fc["FormH2"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@l1", fc["Label1"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@ph1", fc["Placeholder1"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@l2", fc["Label2"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@ph2", fc["Placeholder2"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@l3", fc["Label3"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@ph3", fc["Placeholder3"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@l4", fc["Label4"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@ph4", fc["Placeholder4"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@btn", fc["ButtonText"].ToString() ?? "");
                }
                else if (section == "Info")
                {
                    query = "UPDATE ContactSettings SET InfoH2=@ih, Strong1=@s1, InfoP1=@ip1, Strong2=@s2, InfoP2=@ip2, Strong3=@s3, InfoP3=@ip3, Strong4=@s4, InfoP4=@ip4";
                    cmd.Parameters.AddWithValue("@ih", fc["InfoH2"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@s1", fc["Strong1"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@ip1", fc["InfoP1"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@s2", fc["Strong2"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@ip2", fc["InfoP2"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@s3", fc["Strong3"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@ip3", fc["InfoP3"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@s4", fc["Strong4"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@ip4", fc["InfoP4"].ToString() ?? "");
                }
                else if (section == "Footer")
                {
                    query = "UPDATE ContactSettings SET FooterH2=@f1, FooterP=@f2, NewsH5=@f3, NewsP=@f4";
                    cmd.Parameters.AddWithValue("@f1", fc["FooterH2"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@f2", fc["FooterP"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@f3", fc["NewsH5"].ToString() ?? "");
                    cmd.Parameters.AddWithValue("@f4", fc["NewsP"].ToString() ?? "");
                }

                if (!string.IsNullOrEmpty(query))
                {
                    cmd.CommandText = query;
                    cmd.ExecuteNonQuery();
                }
            }
            return RedirectToAction("adminpaneliletisim");
        }
    }
}