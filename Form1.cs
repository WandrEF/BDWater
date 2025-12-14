using FirebirdSql.Data.FirebirdClient;
using System.Data;

namespace BDWater
{
    public partial class Form1 : Form
    {
        private string connectionString = "Database=localhost:C:\\BD_2\\BDWATERR;User=SYSDBA;Password=masterkey;Dialect=3;Charset=UTF8;";

        public Form1()
        {
            InitializeComponent();
        }

        private void районыToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Raioni raioni = new Raioni();
            raioni.ShowDialog();
        }

        private void groupBox1_Enter(object sender, EventArgs e)
        {

        }

        private void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                using (FbConnection connection = new FbConnection(connectionString))
                {
                    connection.Open();

                    using (FbCommand command = new FbCommand("CALCULATE_WATER_STATISTICS", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;

                        // Добавляем параметры для процедуры (ВСЕ 4 параметра)
                        command.Parameters.Add(new FbParameter("START_DATE", FbDbType.Date));
                        command.Parameters.Add(new FbParameter("END_DATE", FbDbType.Date));
                        command.Parameters.Add(new FbParameter("INDICATOR_NAME", FbDbType.VarChar));
                        command.Parameters.Add(new FbParameter("DISTRICT_NAME", FbDbType.VarChar));

                        // Устанавливаем значения параметров
                        command.Parameters["START_DATE"].Value = new DateTime(2025, 1, 1);
                        command.Parameters["END_DATE"].Value = DateTime.Now;
                        command.Parameters["INDICATOR_NAME"].Value = "mineralization";
                        command.Parameters["DISTRICT_NAME"].Value = GetFirstDistrictName(); // Используем реальный район

                        using (FbDataReader reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                // Проверяем, что значение не NULL
                                if (!reader.IsDBNull(reader.GetOrdinal("AVG_VALUE")))
                                {
                                    decimal avgMineralization = reader.GetDecimal(reader.GetOrdinal("AVG_VALUE"));
                                    label2.Text = $"{avgMineralization:F2} мг/л";
                                }
                                else
                                {
                                    label2.Text = "Данные о минерализации отсутствуют";
                                }
                            }
                            else
                            {
                                label2.Text = "Данные о минерализации отсутствуют";
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при расчете средней минерализации: {ex.Message}", "Ошибка",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                label2.Text = "Ошибка загрузки данных";
            }

            try
            {
                using (FbConnection connection = new FbConnection(connectionString))
                {
                    connection.Open();

                    using (FbCommand command = new FbCommand("CALCULATE_WATER_STATISTICS", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;

                        // Добавляем параметры для процедуры (ВСЕ 4 параметра)
                        command.Parameters.Add(new FbParameter("START_DATE", FbDbType.Date));
                        command.Parameters.Add(new FbParameter("END_DATE", FbDbType.Date));
                        command.Parameters.Add(new FbParameter("INDICATOR_NAME", FbDbType.VarChar));
                        command.Parameters.Add(new FbParameter("DISTRICT_NAME", FbDbType.VarChar));

                        // Устанавливаем значения параметров
                        command.Parameters["START_DATE"].Value = new DateTime(2025, 1, 1);
                        command.Parameters["END_DATE"].Value = DateTime.Now;
                        command.Parameters["INDICATOR_NAME"].Value = "hardness";
                        command.Parameters["DISTRICT_NAME"].Value = GetFirstDistrictName(); // Используем реальный район

                        using (FbDataReader reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                // Проверяем, что значение не NULL
                                if (!reader.IsDBNull(reader.GetOrdinal("AVG_VALUE")))
                                {
                                    decimal avgHardness = reader.GetDecimal(reader.GetOrdinal("AVG_VALUE"));
                                    label4.Text = $"{avgHardness:F2} мг-экв/л";
                                }
                                else
                                {
                                    label4.Text = "Данные о жесткости отсутствуют";
                                }
                            }
                            else
                            {
                                label4.Text = "Данные о жесткости отсутствуют";
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при расчете средней жесткости: {ex.Message}", "Ошибка",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                label4.Text = "Ошибка загрузки данных";
            }

            try
            {
                using (FbConnection connection = new FbConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
SELECT FIRST 2 
    ws.SAMPLE_DATE,
    wqi.PH_LEVEL
FROM WATER_SAMPLES ws
INNER JOIN WATER_QUALITY_INDICATORS wqi ON ws.SAMPLE_ID = wqi.SAMPLE_ID
WHERE wqi.PH_LEVEL IS NOT NULL
ORDER BY ws.SAMPLE_DATE DESC, ws.SAMPLE_TIME DESC";

                    using (FbCommand command = new FbCommand(query, connection))
                    {
                        using (FbDataReader reader = command.ExecuteReader())
                        {
                            List<string> sampleInfo = new List<string>();

                            while (reader.Read())
                            {
                                DateTime sampleDate = reader.GetDateTime(reader.GetOrdinal("SAMPLE_DATE"));

                                // Проверяем, что PH_LEVEL не NULL (хотя мы уже отфильтровали в запросе)
                                if (!reader.IsDBNull(reader.GetOrdinal("PH_LEVEL")))
                                {
                                    decimal phLevel = reader.GetDecimal(reader.GetOrdinal("PH_LEVEL"));
                                    string info = $"{sampleDate:yyyy-MM-dd} - {phLevel:F1} pH";
                                    sampleInfo.Add(info);
                                }
                            }

                            if (sampleInfo.Count >= 2)
                            {
                                label6.Text = sampleInfo[0];  // Самая ранняя запись
                                label7.Text = sampleInfo[1];  // Вторая самая ранняя запись
                            }
                            else if (sampleInfo.Count == 1)
                            {
                                label6.Text = sampleInfo[0];
                                label7.Text = "Нет данных";
                            }
                            else
                            {
                                label6.Text = "Нет данных";
                                label7.Text = "Нет данных";
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке данных проб: {ex.Message}", "Ошибка",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                label6.Text = "Ошибка загрузки";
                label7.Text = "Ошибка загрузки";
            }
        }

        // Метод для получения первого района из базы данных
        private string GetFirstDistrictName()
        {
            try
            {
                using (FbConnection connection = new FbConnection(connectionString))
                {
                    connection.Open();
                    using (FbCommand command = new FbCommand("SELECT FIRST 1 DISTRICT_NAME FROM DISTRICTS", connection))
                    {
                        object result = command.ExecuteScalar();
                        return result?.ToString() ?? "Центральный"; // Значение по умолчанию
                    }
                }
            }
            catch (Exception)
            {
                return "Центральный"; // Значение по умолчанию в случае ошибки
            }
        }

        private void пробыВодыToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Probi probi = new Probi();
            probi.ShowDialog(this);
        }

        private void аналитикаToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Analysis analysis = new Analysis();
            analysis.ShowDialog(this);
        }

        private void пробыВодыToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            Water_samples ws = new Water_samples();
            ws.ShowDialog(this);
        }
    }
}
