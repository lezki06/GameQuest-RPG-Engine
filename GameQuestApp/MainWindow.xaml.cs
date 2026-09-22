using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Collections.Generic;

namespace GameQuestApp
{
    public partial class MainWindow : Window
    {
        private DatabaseManager dbManager;
        private int currentUserId = -1;
        private string currentUserRole = "";

        // State variables for Expedition
        private bool isEncounterEnemy = false;
        private int currentEncounterId = 0;
        private int currentEncounterLevel = 0;
        private string currentEncounterName = "";
        private int currentEncounterReward = 0; 
        private double currentEncounterDropChance = 0;

        public MainWindow()
        {
            InitializeComponent();
            dbManager = new DatabaseManager();
        }

        private void Window_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
                this.DragMove();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void BtnMinimize_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void BtnMaximize_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = this.WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Password;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                lblLoginError.Text = "Username and password are required.";
                return;
            }

            try
            {
                string query = "SELECT user_id, role, password_hash FROM Users WHERE username = @user";
                var parameters = new Dictionary<string, object> { { "@user", username } };
                DataTable dt = dbManager.ExecuteQuery(query, parameters);

                if (dt.Rows.Count > 0)
                {
                    string storedHash = dt.Rows[0]["password_hash"].ToString();
                    
                    if (storedHash == password || storedHash.StartsWith("hash_")) 
                    {
                        currentUserId = Convert.ToInt32(dt.Rows[0]["user_id"]);
                        currentUserRole = dt.Rows[0]["role"].ToString();
                        
                        dbManager.ExecuteNonQuery("UPDATE Users SET last_active = NOW() WHERE user_id = @id", new Dictionary<string, object> { {"@id", currentUserId} });

                        lblWelcome.Text = $"Welcome, {username} ({currentUserRole})";
                        lblDashboardTitle.Text = currentUserRole == "admin" ? "Admin Dashboard" : "User Dashboard";
                        
                        btnMenuAdmin.Visibility = currentUserRole == "admin" ? Visibility.Visible : Visibility.Collapsed;
                        btnMenuLoot.Visibility = currentUserRole == "admin" ? Visibility.Visible : Visibility.Collapsed;
                        AdminItemEditor.Visibility = currentUserRole == "admin" ? Visibility.Visible : Visibility.Collapsed;

                        LoginPanel.Visibility = Visibility.Collapsed;
                        DashboardPanel.Visibility = Visibility.Visible;
                        
                        MenuCharacters_Click(null, null);
                    }
                    else
                    {
                        lblLoginError.Text = "Invalid password.";
                    }
                }
                else
                {
                    lblLoginError.Text = "User not found.";
                }
            }
            catch (Exception ex)
            {
                lblLoginError.Text = "DB Error: " + ex.Message;
            }
        }

        private void BtnRegister_Click(object sender, RoutedEventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Password;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                lblLoginError.Text = "Username and password are required to register.";
                return;
            }

            try
            {
                string checkQuery = "SELECT COUNT(*) FROM Users WHERE username = @user";
                long count = Convert.ToInt64(dbManager.ExecuteScalar(checkQuery, new Dictionary<string, object> { { "@user", username } }));
                
                if (count > 0)
                {
                    lblLoginError.Text = "Username already exists.";
                    return;
                }

                string insertQuery = "INSERT INTO Users (username, password_hash, role) VALUES (@user, @pass, 'player')";
                dbManager.ExecuteNonQuery(insertQuery, new Dictionary<string, object> { { "@user", username }, { "@pass", password } });
                
                lblLoginError.Foreground = System.Windows.Media.Brushes.LightGreen;
                lblLoginError.Text = "Registered successfully. You can now login.";
            }
            catch (Exception ex)
            {
                lblLoginError.Text = "DB Error: " + ex.Message;
            }
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            currentUserId = -1;
            currentUserRole = "";
            DashboardPanel.Visibility = Visibility.Collapsed;
            LoginPanel.Visibility = Visibility.Visible;
            txtPassword.Password = "";
            lblLoginError.Text = "";
        }

        private void HideAllViews()
        {
            ViewCharacters.Visibility = Visibility.Collapsed;
            ViewInventory.Visibility = Visibility.Collapsed;
            ViewSkills.Visibility = Visibility.Collapsed;
            ViewMarket.Visibility = Visibility.Collapsed;
            ViewItems.Visibility = Visibility.Collapsed;
            ViewExpeditions.Visibility = Visibility.Collapsed;
            ViewQueries.Visibility = Visibility.Collapsed;
            ViewAdmin.Visibility = Visibility.Collapsed;
            ViewLootEditor.Visibility = Visibility.Collapsed;
        }

        private void MenuCharacters_Click(object sender, RoutedEventArgs e)
        {
            HideAllViews();
            ViewCharacters.Visibility = Visibility.Visible;
            LoadCharacters();
        }

        private void MenuInventory_Click(object sender, RoutedEventArgs e)
        {
            HideAllViews();
            ViewInventory.Visibility = Visibility.Visible;
            
            string query = "SELECT character_id, name FROM Characters WHERE user_id = @uid";
            var param = new Dictionary<string, object>();
            if (currentUserRole != "admin") param.Add("@uid", currentUserId);
            else query = "SELECT character_id, CONCAT(name, ' (User: ', user_id, ')') as name FROM Characters"; // admin sees all
            
            try
            {
                DataTable dt = dbManager.ExecuteQuery(query, param);
                cmbInventoryChar.ItemsSource = dt.DefaultView;
                dgInventory.ItemsSource = null;
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void MenuSkills_Click(object sender, RoutedEventArgs e)
        {
            HideAllViews();
            ViewSkills.Visibility = Visibility.Visible;
            
            string query = "SELECT character_id, name FROM Characters WHERE user_id = @uid";
            var param = new Dictionary<string, object>();
            if (currentUserRole != "admin") param.Add("@uid", currentUserId);
            else query = "SELECT character_id, CONCAT(name, ' (User: ', user_id, ')') as name FROM Characters";
            
            try
            {
                DataTable dt = dbManager.ExecuteQuery(query, param);
                cmbSkillChar.ItemsSource = dt.DefaultView;
                icSkills.ItemsSource = null;
                lblSkillPoints.Text = "Points: 0";
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void MenuMarket_Click(object sender, RoutedEventArgs e)
        {
            HideAllViews();
            ViewMarket.Visibility = Visibility.Visible;
            
            string query = "SELECT character_id, name FROM Characters WHERE user_id = @uid";
            try
            {
                DataTable dt = dbManager.ExecuteQuery(query, new Dictionary<string, object> { {"@uid", currentUserId} });
                cmbMarketChar.ItemsSource = dt.DefaultView;
                LoadMarketItems();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void MenuItems_Click(object sender, RoutedEventArgs e)
        {
            HideAllViews();
            ViewItems.Visibility = Visibility.Visible;
            LoadItems();
        }

        private void MenuExpeditions_Click(object sender, RoutedEventArgs e)
        {
            HideAllViews();
            ViewExpeditions.Visibility = Visibility.Visible;
            
            string query = "SELECT character_id, name FROM Characters WHERE user_id = @uid";
            try
            {
                DataTable dt = dbManager.ExecuteQuery(query, new Dictionary<string, object> { {"@uid", currentUserId} });
                cmbExpeditionChar.ItemsSource = dt.DefaultView;
                ExpeditionOutcomePanel.Visibility = Visibility.Collapsed;
                PendingEncounterPanel.Visibility = Visibility.Collapsed;
                lblExpeditionTitle.Text = "Ready for an adventure?";
                lblExpeditionDesc.Text = "Select your character and explore to see what encounters await you.";
                lblExpeditionTitle.Foreground = System.Windows.Media.Brushes.White;

                lblExpeditionLevel.Text = "Lvl: -";
                lblExpeditionHP.Text = "HP: -";
                lblExpeditionXP.Text = "XP: -";
                lblExpeditionGold.Text = "Gold: -";
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void UpdateExpeditionStats()
        {
            if (cmbExpeditionChar.SelectedValue == null) return;
            int cid = Convert.ToInt32(cmbExpeditionChar.SelectedValue);

            try
            {
                string query = "SELECT level, hp, xp, xp_to_next, gold FROM Characters WHERE character_id = @cid";
                DataTable dt = dbManager.ExecuteQuery(query, new Dictionary<string, object> { { "@cid", cid } });
                
                if (dt.Rows.Count > 0)
                {
                    lblExpeditionLevel.Text = $"Lvl: {dt.Rows[0]["level"]}";
                    lblExpeditionHP.Text = $"HP: {dt.Rows[0]["hp"]}";
                    lblExpeditionXP.Text = $"XP: {dt.Rows[0]["xp"]} / {dt.Rows[0]["xp_to_next"]}";
                    lblExpeditionGold.Text = $"Gold: {dt.Rows[0]["gold"]}";
                }
            }
            catch (Exception)
            {
                // Ignore silent errors for UI updates
            }
        }

        private void CmbExpeditionChar_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            UpdateExpeditionStats();
        }

        private void BtnSearchEncounter_Click(object sender, RoutedEventArgs e)
        {
            if (cmbExpeditionChar.SelectedValue == null)
            {
                MessageBox.Show("Please select a character first!", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Random rnd = new Random();
            ExpeditionOutcomePanel.Visibility = Visibility.Collapsed;
            PendingEncounterPanel.Visibility = Visibility.Visible;

            try
            {
                isEncounterEnemy = rnd.Next(100) < 70; // %70 Düşman, %30 Sandık

                if (isEncounterEnemy)
                {
                    DataTable dtEnemy = dbManager.ExecuteQuery("SELECT * FROM Enemies ORDER BY RAND() LIMIT 1");
                    if (dtEnemy.Rows.Count > 0)
                    {
                        currentEncounterId = Convert.ToInt32(dtEnemy.Rows[0]["enemy_id"]);
                        currentEncounterName = dtEnemy.Rows[0]["name"].ToString();
                        int minLvl = Convert.ToInt32(dtEnemy.Rows[0]["level_range_min"]);
                        int maxLvl = Convert.ToInt32(dtEnemy.Rows[0]["level_range_max"]);
                        currentEncounterReward = Convert.ToInt32(dtEnemy.Rows[0]["xp_reward"]);
                        currentEncounterDropChance = Convert.ToDouble(dtEnemy.Rows[0]["gold_drop_chance"]);
                        
                        currentEncounterLevel = rnd.Next(minLvl, maxLvl + 1);

                        lblEncounterName.Text = "An Enemy Appeared!";
                        lblEncounterName.Foreground = System.Windows.Media.Brushes.OrangeRed;
                        lblEncounterInfo.Text = $"Type: {currentEncounterName} (Level {currentEncounterLevel})";
                        
                        btnFightEncounter.Content = "FIGHT";
                        btnFightEncounter.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(139, 0, 0)); // DarkRed
                    }
                }
                else
                {
                    DataTable dtChest = dbManager.ExecuteQuery("SELECT * FROM Chests ORDER BY RAND() LIMIT 1");
                    if (dtChest.Rows.Count > 0)
                    {
                        currentEncounterId = Convert.ToInt32(dtChest.Rows[0]["chest_id"]);
                        currentEncounterName = dtChest.Rows[0]["chest_name"].ToString();
                        currentEncounterLevel = Convert.ToInt32(dtChest.Rows[0]["req_level"]);
                        currentEncounterReward = Convert.ToInt32(dtChest.Rows[0]["gold_amount"]);

                        lblEncounterName.Text = "You Found a Chest!";
                        lblEncounterName.Foreground = System.Windows.Media.Brushes.Gold;
                        lblEncounterInfo.Text = $"Chest: {currentEncounterName} (Req. Level: {currentEncounterLevel})";
                        
                        btnFightEncounter.Content = "OPEN";
                        btnFightEncounter.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(218, 165, 32)); // Goldenrod
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnFleeEncounter_Click(object sender, RoutedEventArgs e)
        {
            PendingEncounterPanel.Visibility = Visibility.Collapsed;
            ExpeditionOutcomePanel.Visibility = Visibility.Visible;
            
            lblOutcomeResult.Text = "FLED";
            lblOutcomeResult.Foreground = System.Windows.Media.Brushes.Gray;
            lblOutcomeDetails.Text = isEncounterEnemy ? "You avoided the enemy and retreated safely." : "You walked away without opening the chest.";
            icExpeditionLoot.ItemsSource = null;
        }

        private void BtnFightEncounter_Click(object sender, RoutedEventArgs e)
        {
            PendingEncounterPanel.Visibility = Visibility.Collapsed;
            
            if (cmbExpeditionChar.SelectedValue == null) return;
            int cid = Convert.ToInt32(cmbExpeditionChar.SelectedValue);
            Random rnd = new Random();

            try
            {
                DataTable dtChar = dbManager.ExecuteQuery("SELECT level, xp, gold, xp_to_next FROM Characters WHERE character_id = @cid", new Dictionary<string, object> { {"@cid", cid} });
                if (dtChar.Rows.Count == 0) return;
                
                int charLevel = Convert.ToInt32(dtChar.Rows[0]["level"]);
                int charXp = Convert.ToInt32(dtChar.Rows[0]["xp"]);
                int charGold = Convert.ToInt32(dtChar.Rows[0]["gold"]);
                int xpToNext = Convert.ToInt32(dtChar.Rows[0]["xp_to_next"]);

                ExpeditionOutcomePanel.Visibility = Visibility.Visible;
                List<object> droppedItems = new List<object>();

                if (isEncounterEnemy)
                {
                    if (charLevel >= currentEncounterLevel)
                    {
                        // KAZANDI
                        int goldGained = rnd.NextDouble() <= currentEncounterDropChance ? currentEncounterLevel * rnd.Next(5, 15) : 0;
                        
                        DataTable dtLoot = dbManager.ExecuteQuery("SELECT l.item_id, i.name, l.drop_chance FROM Loot_Tables l JOIN Items i ON l.item_id = i.item_id WHERE l.enemy_id = @eid", new Dictionary<string, object>{{"@eid", currentEncounterId}});
                        foreach(DataRow row in dtLoot.Rows)
                        {
                            if (rnd.NextDouble() <= Convert.ToDouble(row["drop_chance"]))
                            {
                                int itemId = Convert.ToInt32(row["item_id"]);
                                dbManager.ExecuteNonQuery("INSERT INTO Inventory (character_id, item_id) VALUES (@cid, @iid)", new Dictionary<string, object>{{"@cid", cid}, {"@iid", itemId}});
                                droppedItems.Add(new { name = "★ " + row["name"].ToString() });
                            }
                        }

                        charXp += currentEncounterReward;
                        charGold += goldGained;

                        bool leveledUp = false;
                        while (charXp >= xpToNext)
                        {
                            charXp -= xpToNext;
                            charLevel++;
                            xpToNext = charLevel * 100;
                            leveledUp = true;
                            dbManager.ExecuteNonQuery("UPDATE Characters SET hp=hp+10, mana=mana+5, strength=strength+1, agility=agility+1, intelligence=intelligence+1, skill_points=skill_points+1 WHERE character_id=@cid", new Dictionary<string, object>{{"@cid", cid}});
                        }

                        dbManager.ExecuteNonQuery("UPDATE Characters SET level=@lvl, xp=@xp, xp_to_next=@xtn, gold=@gold WHERE character_id=@cid", 
                            new Dictionary<string, object>{{"@lvl", charLevel}, {"@xp", charXp}, {"@xtn", xpToNext}, {"@gold", charGold}, {"@cid", cid}});

                        lblOutcomeResult.Text = "VICTORY!";
                        lblOutcomeResult.Foreground = System.Windows.Media.Brushes.LightGreen;
                        lblOutcomeDetails.Text = $"Lv.{currentEncounterLevel} {currentEncounterName} defeated!\nRewarded: {currentEncounterReward} XP, {goldGained} Gold." + (leveledUp ? "\nLEVEL UP!" : "");
                    }
                    else
                    {
                        // KAYBETTİ (Ceza)
                        int lostXp = Math.Min(charXp, currentEncounterLevel * 10);
                        int lostGold = (int)(charGold * 0.15);
                        
                        charXp -= lostXp;
                        charGold -= lostGold;

                        dbManager.ExecuteNonQuery("UPDATE Characters SET xp=@xp, gold=@gold WHERE character_id=@cid", 
                            new Dictionary<string, object>{{"@xp", charXp}, {"@gold", charGold}, {"@cid", cid}});

                        lblOutcomeResult.Text = "DEFEAT!";
                        lblOutcomeResult.Foreground = System.Windows.Media.Brushes.Red;
                        lblOutcomeDetails.Text = $"Lv.{currentEncounterLevel} {currentEncounterName} was too strong for you.\nPenalty: Lost {lostXp} XP, {lostGold} Gold.";
                    }
                }
                else
                {
                    // SANDIK
                    if (charLevel >= currentEncounterLevel)
                    {
                        DataTable dtLoot = dbManager.ExecuteQuery("SELECT l.item_id, i.name, l.drop_chance FROM Loot_Tables l JOIN Items i ON l.item_id = i.item_id WHERE l.chest_id = @cid", new Dictionary<string, object>{{"@cid", currentEncounterId}});
                        foreach(DataRow row in dtLoot.Rows)
                        {
                            if (rnd.NextDouble() <= Convert.ToDouble(row["drop_chance"]))
                            {
                                int itemId = Convert.ToInt32(row["item_id"]);
                                dbManager.ExecuteNonQuery("INSERT INTO Inventory (character_id, item_id) VALUES (@cid, @iid)", new Dictionary<string, object>{{"@cid", cid}, {"@iid", itemId}});
                                droppedItems.Add(new { name = "★ " + row["name"].ToString() });
                            }
                        }

                        charGold += currentEncounterReward;
                        dbManager.ExecuteNonQuery("UPDATE Characters SET gold=@gold WHERE character_id=@cid", new Dictionary<string, object>{{"@gold", charGold}, {"@cid", cid}});

                        lblOutcomeResult.Text = "TREASURE!";
                        lblOutcomeResult.Foreground = System.Windows.Media.Brushes.Gold;
                        lblOutcomeDetails.Text = $"'{currentEncounterName}' opened!\nRewarded: {currentEncounterReward} Gold.";
                    }
                    else
                    {
                        lblOutcomeResult.Text = "LOCKED CHEST";
                        lblOutcomeResult.Foreground = System.Windows.Media.Brushes.Gray;
                        lblOutcomeDetails.Text = $"You found '{currentEncounterName}' but your level is too low to open it! (Required: Lv.{currentEncounterLevel})";
                    }
                }

                icExpeditionLoot.ItemsSource = droppedItems;
                LoadCharacters(); 
                UpdateExpeditionStats();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error during expedition: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void MenuQueries_Click(object sender, RoutedEventArgs e)
        {
            HideAllViews();
            ViewQueries.Visibility = Visibility.Visible;
        }

        private void MenuAdmin_Click(object sender, RoutedEventArgs e)
        {
            if (currentUserRole != "admin") return;
            HideAllViews();
            ViewAdmin.Visibility = Visibility.Visible;
            LoadUsers();
        }

        private void MenuLoot_Click(object sender, RoutedEventArgs e)
        {
            if (currentUserRole != "admin") return;
            HideAllViews();
            ViewLootEditor.Visibility = Visibility.Visible;
            LoadLootEditorData();
        }

        // --- CHARACTERS (CRUD & PROGRESSION) ---
        private void LoadCharacters(string search = "")
        {
            string query = "SELECT character_id, name, level, CONCAT(xp, '/', xp_to_next) AS XP, hp, mana, strength as STR, agility as AGI, intelligence as INTEL, skill_points, gold FROM Characters WHERE user_id = @uid";
            if (currentUserRole == "admin") query = "SELECT character_id, user_id, name, level, CONCAT(xp, '/', xp_to_next) AS XP, hp, mana, strength as STR, agility as AGI, intelligence as INTEL, skill_points, gold FROM Characters";
            
            var param = new Dictionary<string, object>();
            if (currentUserRole != "admin") param.Add("@uid", currentUserId);

            if (!string.IsNullOrEmpty(search))
            {
                query += (currentUserRole == "admin" ? " WHERE " : " AND ") + "name LIKE @search";
                param.Add("@search", "%" + search + "%");
            }

            try
            {
                dgCharacters.ItemsSource = dbManager.ExecuteQuery(query, param).DefaultView;
                btnRenameChar.IsEnabled = false;
                btnTrainChar.IsEnabled = false;
                btnDeleteChar.IsEnabled = false;

                // Update stat cards
                try
                {
                    var totalChars = dbManager.ExecuteScalar("SELECT COUNT(*) FROM Characters");
                    var avgLevel   = dbManager.ExecuteScalar("SELECT ROUND(AVG(level),1) FROM Characters");
                    var totalUsers = dbManager.ExecuteScalar("SELECT COUNT(*) FROM Users");
                    lblStatTotalChars.Text = totalChars?.ToString() ?? "–";
                    lblStatAvgLevel.Text   = avgLevel?.ToString()   ?? "–";
                    lblStatTotalUsers.Text = totalUsers?.ToString()  ?? "–";
                }
                catch { /* stat cards are optional */ }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void BtnSearchChar_Click(object sender, RoutedEventArgs e) => LoadCharacters(txtSearchChar.Text.Trim());

        private void BtnAddChar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string query = "INSERT INTO Characters (user_id, name, level, gold) VALUES (@uid, @name, 1, 1000)"; // Gave 1000 gold for market
                dbManager.ExecuteNonQuery(query, new Dictionary<string, object> { 
                    {"@uid", currentUserId}, 
                    {"@name", "NewHero_" + new Random().Next(1000, 9999)}
                });
                LoadCharacters();
                MessageBox.Show("Character created with 1000 initial gold!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void DgCharacters_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            bool hasSelection = dgCharacters.SelectedItem != null;
            btnRenameChar.IsEnabled = hasSelection;
            btnTrainChar.IsEnabled = hasSelection;
            btnDeleteChar.IsEnabled = hasSelection;
            if (hasSelection)
            {
                DataRowView row = (DataRowView)dgCharacters.SelectedItem;
                txtRenameChar.Text = row["name"].ToString();
            }
        }

        private void BtnRenameChar_Click(object sender, RoutedEventArgs e)
        {
            if (dgCharacters.SelectedItem == null) return;
            DataRowView row = (DataRowView)dgCharacters.SelectedItem;
            int cid = Convert.ToInt32(row["character_id"]);
            string newName = txtRenameChar.Text.Trim();

            if (string.IsNullOrEmpty(newName)) return;

            try
            {
                dbManager.ExecuteNonQuery("UPDATE Characters SET name = @name WHERE character_id = @cid", new Dictionary<string, object> { {"@name", newName}, {"@cid", cid} });
                LoadCharacters();
            }
            catch (Exception ex) { MessageBox.Show("Error updating character: " + ex.Message); }
        }

        private void BtnDeleteChar_Click(object sender, RoutedEventArgs e)
        {
            if (dgCharacters.SelectedItem == null) return;
            DataRowView row = (DataRowView)dgCharacters.SelectedItem;
            int cid = Convert.ToInt32(row["character_id"]);

            if (MessageBox.Show($"Are you sure you want to delete character '{row["name"]}'?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    dbManager.ExecuteNonQuery("DELETE FROM Characters WHERE character_id = @cid", new Dictionary<string, object> { {"@cid", cid} });
                    LoadCharacters();
                }
                catch (Exception ex) { MessageBox.Show("Error deleting character: " + ex.Message); }
            }
        }

        private void BtnTrainChar_Click(object sender, RoutedEventArgs e)
        {
            if (dgCharacters.SelectedItem == null) return;
            DataRowView row = (DataRowView)dgCharacters.SelectedItem;
            int cid = Convert.ToInt32(row["character_id"]);

            try
            {
                var dt = dbManager.ExecuteQuery("SELECT level, xp, xp_to_next, hp, mana, strength, agility, intelligence, skill_points FROM Characters WHERE character_id = @cid", new Dictionary<string, object> { {"@cid", cid} });
                if (dt.Rows.Count == 0) return;

                int level = Convert.ToInt32(dt.Rows[0]["level"]);
                int xp = Convert.ToInt32(dt.Rows[0]["xp"]);
                int xpToNext = Convert.ToInt32(dt.Rows[0]["xp_to_next"]);
                int hp = Convert.ToInt32(dt.Rows[0]["hp"]);
                int mana = Convert.ToInt32(dt.Rows[0]["mana"]);
                int str = Convert.ToInt32(dt.Rows[0]["strength"]);
                int agi = Convert.ToInt32(dt.Rows[0]["agility"]);
                int intel = Convert.ToInt32(dt.Rows[0]["intelligence"]);
                int sp = Convert.ToInt32(dt.Rows[0]["skill_points"]);

                int gainedXp = new Random().Next(40, 80);
                xp += gainedXp;
                bool leveledUp = false;

                // Progression Rule: Level Up logic
                while (xp >= xpToNext)
                {
                    xp -= xpToNext;
                    level++;
                    xpToNext = level * 100; // Daha sakin, lineer XP artışı (100, 200, 300...)
                    
                    // Stats scaling logic (Daha dengeli)
                    hp += 10;
                    mana += 5;
                    str += 1;
                    agi += 1;
                    intel += 1;
                    sp += 1; // Gain skill points for the Skill Tree
                    
                    leveledUp = true;
                }

                string updateQuery = "UPDATE Characters SET level=@l, xp=@x, xp_to_next=@xtn, hp=@h, mana=@m, strength=@s, agility=@a, intelligence=@i, skill_points=@sp WHERE character_id=@cid";
                dbManager.ExecuteNonQuery(updateQuery, new Dictionary<string, object> {
                    {"@l", level}, {"@x", xp}, {"@xtn", xpToNext}, {"@h", hp}, {"@m", mana},
                    {"@s", str}, {"@a", agi}, {"@i", intel}, {"@sp", sp}, {"@cid", cid}
                });

                if (leveledUp)
                    MessageBox.Show($"Level Up! You are now Level {level}.\nStats Increased (STR+3, AGI+2, INT+2, HP+20).\nGained 1 Skill Point!", "Progression", MessageBoxButton.OK, MessageBoxImage.Information);
                else
                    MessageBox.Show($"Trained successfully! Gained {gainedXp} XP.\nCurrent XP: {xp}/{xpToNext}", "Training", MessageBoxButton.OK, MessageBoxImage.Information);

                LoadCharacters();
            }
            catch (Exception ex) { MessageBox.Show("Error training: " + ex.Message); }
        }

        // --- INVENTORY ---
        private void CmbInventoryChar_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            LoadInventory();
        }

        private void LoadInventory()
        {
            if (cmbInventoryChar.SelectedValue == null) return;
            int cid = Convert.ToInt32(cmbInventoryChar.SelectedValue);

            string query = @"SELECT inv.inventory_id, i.name AS ItemName, i.rarity AS Rarity, i.slot_type AS Slot, 
                                    inv.quantity AS Quantity, inv.is_equipped AS Equipped,
                                    i.stat_bonus_str AS BonusSTR, i.stat_bonus_agi AS BonusAGI, i.stat_bonus_int AS BonusINT
                             FROM Inventory inv JOIN Items i ON inv.item_id = i.item_id 
                             WHERE inv.character_id = @cid";
            try
            {
                DataTable dt = dbManager.ExecuteQuery(query, new Dictionary<string, object> { {"@cid", cid} });
                dgInventory.ItemsSource = dt.DefaultView;
                btnEquipItem.IsEnabled = false;
                btnUnequipItem.IsEnabled = false;
                lblEquipInfo.Text = "";
                
                // Görsel slotları güncelle
                UpdateVisualSlots(dt);
            }
            catch (Exception ex) { MessageBox.Show("Error loading inventory: " + ex.Message); }
        }

        private void UpdateVisualSlots(DataTable inv)
        {
            // Önce tüm slotları sıfırlayalım (Boşaltalım)
            var emptyBg = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(51, 51, 51));
            txtSlotHelmet.Text = "HEAD"; SlotHelmet.Background = emptyBg;
            txtSlotWeapon.Text = "WEAPON"; SlotWeapon.Background = emptyBg;
            txtSlotChest.Text = "CHEST"; SlotChest.Background = emptyBg;
            txtSlotShield.Text = "SHIELD"; SlotShield.Background = emptyBg;
            txtSlotLegs.Text = "LEGS"; SlotLegs.Background = emptyBg;
            txtSlotRing.Text = "RING"; SlotRing.Background = emptyBg;
            txtSlotBoots.Text = "BOOTS"; SlotBoots.Background = emptyBg;

            int totalStr = 0, totalAgi = 0, totalInt = 0;

            // Takılı olan eşyaları yerleştirelim
            foreach (DataRow row in inv.Rows)
            {
                if (Convert.ToInt32(row["Equipped"]) == 1)
                {
                    string slotType = row["Slot"].ToString();
                    string itemName = row["ItemName"].ToString();
                    string rarity = row["Rarity"].ToString();
                    int bonusStr = Convert.ToInt32(row["BonusSTR"]);
                    int bonusAgi = Convert.ToInt32(row["BonusAGI"]);
                    int bonusInt = Convert.ToInt32(row["BonusINT"]);

                    totalStr += bonusStr;
                    totalAgi += bonusAgi;
                    totalInt += bonusInt;

                    // Rarity'ye göre slot rengi
                    System.Windows.Media.Color slotColor;
                    switch (rarity)
                    {
                        case "Legendary": slotColor = System.Windows.Media.Color.FromRgb(255, 165, 0); break;   // Turuncu
                        case "Epic":      slotColor = System.Windows.Media.Color.FromRgb(163, 53, 238); break;  // Mor
                        case "Rare":      slotColor = System.Windows.Media.Color.FromRgb(0, 112, 221); break;   // Mavi
                        case "Uncommon":  slotColor = System.Windows.Media.Color.FromRgb(30, 178, 0); break;    // Yeşil
                        default:          slotColor = System.Windows.Media.Color.FromRgb(0, 100, 200); break;   // Varsayılan
                    }
                    var highlightBrush = new System.Windows.Media.SolidColorBrush(slotColor);

                    switch (slotType)
                    {
                        case "Helmet": txtSlotHelmet.Text = itemName; SlotHelmet.Background = highlightBrush; break;
                        case "Weapon": txtSlotWeapon.Text = itemName; SlotWeapon.Background = highlightBrush; break;
                        case "Chest":  txtSlotChest.Text = itemName;  SlotChest.Background = highlightBrush;  break;
                        case "Shield": txtSlotShield.Text = itemName; SlotShield.Background = highlightBrush; break;
                        case "Legs":   txtSlotLegs.Text = itemName;   SlotLegs.Background = highlightBrush;   break;
                        case "Ring":   txtSlotRing.Text = itemName;   SlotRing.Background = highlightBrush;   break;
                        case "Boots":  txtSlotBoots.Text = itemName;  SlotBoots.Background = highlightBrush;  break;
                    }
                }
            }

            // Toplam buff gösterimi
            txtTotalBuffSTR.Text = $"STR +{totalStr}";
            txtTotalBuffAGI.Text = $"AGI +{totalAgi}";
            txtTotalBuffINT.Text = $"INT +{totalInt}";
        }

        private void DgInventory_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            bool hasSel = dgInventory.SelectedItem != null;
            btnEquipItem.IsEnabled = hasSel;
            btnUnequipItem.IsEnabled = hasSel;
        }

        private void DgInventory_PreviewMouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
        {
            // Shift + Mouse Wheel = yatay kaydırma
            if (System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Shift)
            {
                var scrollViewer = FindVisualChild<ScrollViewer>(dgInventory);
                if (scrollViewer != null)
                {
                    scrollViewer.ScrollToHorizontalOffset(scrollViewer.HorizontalOffset - e.Delta);
                    e.Handled = true;
                }
            }
        }

        private static T FindVisualChild<T>(System.Windows.DependencyObject parent) where T : System.Windows.DependencyObject
        {
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
                if (child is T result) return result;
                var found = FindVisualChild<T>(child);
                if (found != null) return found;
            }
            return null;
        }

        private void BtnEquipItem_Click(object sender, RoutedEventArgs e)
        {
            if (dgInventory.SelectedItem == null || cmbInventoryChar.SelectedValue == null) return;
            DataRowView row = (DataRowView)dgInventory.SelectedItem;
            int inv_id = Convert.ToInt32(row["inventory_id"]);
            string slot = row["Slot"].ToString();
            int cid = Convert.ToInt32(cmbInventoryChar.SelectedValue);

            if (slot == "None")
            {
                lblEquipInfo.Text = "This item cannot be equipped.";
                return;
            }

            try
            {
                List<string> queries = new List<string> {
                    "UPDATE Inventory inv JOIN Items i ON inv.item_id = i.item_id SET inv.is_equipped = 0 WHERE inv.character_id = @cid AND i.slot_type = @slot",
                    "UPDATE Inventory SET is_equipped = 1 WHERE inventory_id = @invid"
                };
                List<Dictionary<string, object>> prms = new List<Dictionary<string, object>> {
                    new Dictionary<string, object> { {"@cid", cid}, {"@slot", slot} },
                    new Dictionary<string, object> { {"@invid", inv_id} }
                };
                dbManager.ExecuteTransaction(queries, prms);
                LoadInventory();
                lblEquipInfo.Text = "Item equipped!";
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void BtnUnequipItem_Click(object sender, RoutedEventArgs e)
        {
            if (dgInventory.SelectedItem == null) return;
            DataRowView row = (DataRowView)dgInventory.SelectedItem;
            int inv_id = Convert.ToInt32(row["inventory_id"]);

            try
            {
                dbManager.ExecuteNonQuery("UPDATE Inventory SET is_equipped = 0 WHERE inventory_id = @id", new Dictionary<string, object> { {"@id", inv_id} });
                LoadInventory();
                lblEquipInfo.Text = "Item unequipped!";
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        // --- SKILL TREE ---
        private void CmbSkillChar_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            LoadSkills();
        }

        private void LoadSkills()
        {
            if (cmbSkillChar.SelectedValue == null) return;
            int cid = Convert.ToInt32(cmbSkillChar.SelectedValue);

            try
            {
                var charData = dbManager.ExecuteQuery("SELECT level, skill_points FROM Characters WHERE character_id=@c", new Dictionary<string, object> { { "@c", cid } });
                if (charData.Rows.Count == 0) return;
                
                int currentLevel = Convert.ToInt32(charData.Rows[0]["level"]);
                int skillPoints = Convert.ToInt32(charData.Rows[0]["skill_points"]);
                lblSkillPoints.Text = "Points: " + skillPoints;
                lblSkillLevel.Text = "Level: " + currentLevel;

                string sql = @"
                    SELECT s.skill_id, s.name, s.req_level, 
                    CASE 
                        WHEN cs.is_unlocked = 1 THEN 'Unlocked' 
                        WHEN s.req_level > @l THEN 'Level Low'
                        WHEN EXISTS (
                            SELECT 1 FROM Skill_Prerequisites pr 
                            WHERE pr.skill_id = s.skill_id 
                            AND pr.prerequisite_skill_id NOT IN (
                                SELECT skill_id FROM Character_Skills 
                                WHERE character_id = @c AND is_unlocked = 1
                            )
                        ) THEN 'Locked'
                        ELSE 'Available' 
                    END AS status,
                    (SELECT GROUP_CONCAT(s2.name SEPARATOR ', ') 
                     FROM Skill_Prerequisites pr 
                     JOIN Skills s2 ON pr.prerequisite_skill_id = s2.skill_id 
                     WHERE pr.skill_id = s.skill_id 
                       AND pr.prerequisite_skill_id NOT IN (
                           SELECT skill_id FROM Character_Skills 
                           WHERE character_id = @c AND is_unlocked = 1
                       )) AS missing_prereqs
                    FROM Skills s 
                    LEFT JOIN Character_Skills cs ON s.skill_id = cs.skill_id AND cs.character_id = @c
                    ORDER BY 
                        (SELECT COUNT(*) FROM Skill_Prerequisites WHERE skill_id = s.skill_id) ASC, 
                        s.req_level ASC, 
                        s.skill_id ASC";

                icSkills.ItemsSource = dbManager.ExecuteQuery(sql, new Dictionary<string, object> { { "@c", cid }, { "@l", currentLevel } }).DefaultView;
            }
            catch (Exception ex) { MessageBox.Show("Error loading skills: " + ex.Message); }
        }

        private void BtnSkillNode_Click(object sender, RoutedEventArgs e)
        {
            if (cmbSkillChar.SelectedValue == null) return;
            int sid = Convert.ToInt32(((System.Windows.Controls.Button)sender).Tag);
            int cid = Convert.ToInt32(cmbSkillChar.SelectedValue);

            try
            {
                var charData = dbManager.ExecuteQuery("SELECT skill_points FROM Characters WHERE character_id=@c", new Dictionary<string, object> { { "@c", cid } });
                if (charData.Rows.Count == 0) return;
                
                int skillPoints = Convert.ToInt32(charData.Rows[0]["skill_points"]);
                
                // Fetch the skill status to ensure it can be unlocked
                DataRowView clickedNodeData = null;
                foreach(DataRowView view in icSkills.ItemsSource)
                {
                    if(Convert.ToInt32(view["skill_id"]) == sid)
                    {
                        clickedNodeData = view;
                        break;
                    }
                }
                
                if(clickedNodeData != null)
                {
                    string status = clickedNodeData["status"].ToString();
                    if(status == "Unlocked") { MessageBox.Show("Skill is already unlocked."); return; }
                    if(status == "Level Low") { MessageBox.Show("Your character level is too low for this skill."); return; }
                    if(status == "Locked") { MessageBox.Show("You must unlock prerequisite skills first."); return; }
                    
                    if(skillPoints < 1)
                    {
                        MessageBox.Show("Not enough Skill Points to unlock this skill!");
                        return;
                    }

                    dbManager.ExecuteNonQuery("INSERT INTO Character_Skills (character_id, skill_id, is_unlocked) VALUES (@c, @s, 1) ON DUPLICATE KEY UPDATE is_unlocked=1", new Dictionary<string, object> { { "@c", cid }, { "@s", sid } });
                    dbManager.ExecuteNonQuery("UPDATE Characters SET skill_points = skill_points - 1 WHERE character_id=@c", new Dictionary<string, object> { { "@c", cid } });
                    
                    MessageBox.Show("Skill Unlocked Successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadSkills();
                }
            }
            catch(Exception ex)
            {
                MessageBox.Show("Error unlocking skill: " + ex.Message);
            }
        }

        // --- MARKET ---
        private void CmbMarketChar_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (cmbMarketChar.SelectedValue == null) return;
            int cid = Convert.ToInt32(cmbMarketChar.SelectedValue);
            try
            {
                long gold = Convert.ToInt64(dbManager.ExecuteScalar("SELECT gold FROM Characters WHERE character_id = @cid", new Dictionary<string, object> { {"@cid", cid} }));
                lblMarketGold.Text = "Gold: " + gold;
            }
            catch (Exception) { }
            btnBuyItem.IsEnabled = dgMarket.SelectedItem != null;
            LoadSellInventory(cid);
        }

        private void LoadSellInventory(int characterId)
        {
            try
            {
                string query = @"SELECT inv.inventory_id, i.name AS ItemName, i.rarity AS Rarity, 
                                 i.slot_type AS Slot, i.value AS ItemValue, inv.is_equipped AS IsEquipped,
                                 GREATEST(1, FLOOR(i.value * 
                                    CASE i.rarity 
                                        WHEN 'Common' THEN 0.3
                                        WHEN 'Uncommon' THEN 0.4
                                        WHEN 'Rare' THEN 0.5
                                        WHEN 'Epic' THEN 0.6
                                        WHEN 'Legendary' THEN 0.7
                                        ELSE 0.3
                                    END)) AS SellPrice
                                 FROM Inventory inv 
                                 JOIN Items i ON inv.item_id = i.item_id
                                 WHERE inv.character_id = @cid
                                 ORDER BY i.rarity DESC, i.name";
                var dt = dbManager.ExecuteQuery(query, new Dictionary<string, object> { {"@cid", characterId} });
                dgSellInventory.ItemsSource = dt.DefaultView;
                btnSellItem.IsEnabled = false;
                lblSellPrice.Text = "";
                lblSellInfo.Text = $"Showing {dt.Rows.Count} items in inventory. Select one to sell.";
            }
            catch (Exception ex)
            {
                lblSellInfo.Text = "Error loading inventory: " + ex.Message;
            }
        }

        private void DgSellInventory_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            bool hasSel = dgSellInventory.SelectedItem != null && cmbMarketChar.SelectedValue != null;
            btnSellItem.IsEnabled = hasSel;
            if (hasSel)
            {
                DataRowView row = (DataRowView)dgSellInventory.SelectedItem;
                string name = row["ItemName"].ToString();
                int sellPrice = Convert.ToInt32(row["SellPrice"]);
                bool isEquipped = Convert.ToBoolean(row["IsEquipped"]);
                lblSellPrice.Text = $"💰 {name} → {sellPrice} Gold" + (isEquipped ? " ⚠ EQUIPPED" : "");
            }
            else
            {
                lblSellPrice.Text = "";
            }
        }

        private void BtnSellItem_Click(object sender, RoutedEventArgs e)
        {
            if (dgSellInventory.SelectedItem == null || cmbMarketChar.SelectedValue == null) return;

            DataRowView row = (DataRowView)dgSellInventory.SelectedItem;
            int inv_id = Convert.ToInt32(row["inventory_id"]);
            string itemName = row["ItemName"].ToString();
            int sellPrice = Convert.ToInt32(row["SellPrice"]);
            bool isEquipped = Convert.ToBoolean(row["IsEquipped"]);
            int cid = Convert.ToInt32(cmbMarketChar.SelectedValue);

            // Uyarı: Equipped item satılacaksa
            if (isEquipped)
            {
                var result = MessageBox.Show($"{itemName} is currently equipped! Are you sure you want to sell it?",
                    "Sell Equipped Item", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (result != MessageBoxResult.Yes) return;
            }

            // Normal satış onayı
            var confirm = MessageBox.Show($"Sell {itemName} for {sellPrice} Gold?", 
                "Confirm Sale", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                // item_id'yi inventory'den al
                int item_id = Convert.ToInt32(dbManager.ExecuteScalar(
                    "SELECT item_id FROM Inventory WHERE inventory_id = @iid",
                    new Dictionary<string, object> { {"@iid", inv_id} }));

                // Transaction: inventory'den sil, gold artır, market'e ekle/güncelle
                List<string> queries = new List<string> {
                    "DELETE FROM Inventory WHERE inventory_id = @iid",
                    "UPDATE Characters SET gold = gold + @price WHERE character_id = @cid"
                };
                List<Dictionary<string, object>> prms = new List<Dictionary<string, object>> {
                    new Dictionary<string, object> { {"@iid", inv_id} },
                    new Dictionary<string, object> { {"@price", sellPrice}, {"@cid", cid} }
                };

                dbManager.ExecuteTransaction(queries, prms);

                // Market'e item ekle veya mevcut stoku artır
                try
                {
                    var existing = dbManager.ExecuteScalar(
                        "SELECT market_id FROM Market_Items WHERE item_id = @iid",
                        new Dictionary<string, object> { {"@iid", item_id} });
                    
                    if (existing != null && existing != DBNull.Value)
                    {
                        // Mevcut market item — stoku artır
                        dbManager.ExecuteNonQuery(
                            "UPDATE Market_Items SET stock = stock + 1, is_available = TRUE WHERE item_id = @iid",
                            new Dictionary<string, object> { {"@iid", item_id} });
                    }
                    else
                    {
                        // Yeni market item — satış fiyatının 2 katına koy
                        dbManager.ExecuteNonQuery(
                            "INSERT INTO Market_Items (item_id, price, stock, is_available) VALUES (@iid, @price, 1, TRUE)",
                            new Dictionary<string, object> { {"@iid", item_id}, {"@price", sellPrice * 2} });
                    }
                }
                catch (Exception) { /* Market ekleme başarısız olursa satış yine gerçekleşmiş olur */ }

                // Gold güncelle
                long newGold = Convert.ToInt64(dbManager.ExecuteScalar(
                    "SELECT gold FROM Characters WHERE character_id = @cid",
                    new Dictionary<string, object> { {"@cid", cid} }));
                lblMarketGold.Text = "Gold: " + newGold;

                MessageBox.Show($"Successfully sold {itemName}!\nEarned: {sellPrice} Gold\nNew Balance: {newGold} Gold",
                    "Sale Successful", MessageBoxButton.OK, MessageBoxImage.Information);

                // Listeleri yenile
                LoadSellInventory(cid);
                LoadMarketItems();
                LoadCharacters();
            }
            catch (Exception ex) { MessageBox.Show("Sale failed: " + ex.Message); }
        }

        private void LoadMarketItems(string nameFilter = "", string rarityFilter = "All", string slotFilter = "All", string maxPriceStr = "")
        {
            string query = @"SELECT m.market_id, i.item_id, i.name AS ItemName, i.rarity AS Rarity, i.slot_type, m.price, m.stock 
                             FROM Market_Items m JOIN Items i ON m.item_id = i.item_id 
                             WHERE m.is_available = TRUE AND m.stock > 0";
            var parameters = new Dictionary<string, object>();

            if (!string.IsNullOrEmpty(nameFilter))
            {
                query += " AND i.name LIKE @name";
                parameters.Add("@name", "%" + nameFilter + "%");
            }
            if (!string.IsNullOrEmpty(rarityFilter) && rarityFilter != "All")
            {
                query += " AND i.rarity = @rar";
                parameters.Add("@rar", rarityFilter);
            }
            if (!string.IsNullOrEmpty(slotFilter) && slotFilter != "All")
            {
                query += " AND i.slot_type = @slot";
                parameters.Add("@slot", slotFilter);
            }
            if (!string.IsNullOrEmpty(maxPriceStr) && int.TryParse(maxPriceStr, out int maxPrice))
            {
                query += " AND m.price <= @price";
                parameters.Add("@price", maxPrice);
            }

            try
            {
                dgMarket.ItemsSource = dbManager.ExecuteQuery(query, parameters).DefaultView;
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void BtnFilterMarket_Click(object sender, RoutedEventArgs e)
        {
            string name = txtMarketFilterName.Text.Trim();
            string rarity = cmbMarketFilterRarity.SelectedItem != null ? ((System.Windows.Controls.ComboBoxItem)cmbMarketFilterRarity.SelectedItem).Content.ToString() : "All";
            string slot = cmbMarketFilterSlot.SelectedItem != null ? ((System.Windows.Controls.ComboBoxItem)cmbMarketFilterSlot.SelectedItem).Content.ToString() : "All";
            string maxPrice = txtMarketMaxPrice.Text.Trim();

            LoadMarketItems(name, rarity, slot, maxPrice);
        }

        private void DgMarket_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            btnBuyItem.IsEnabled = dgMarket.SelectedItem != null && cmbMarketChar.SelectedValue != null;
        }

        private void BtnBuyItem_Click(object sender, RoutedEventArgs e)
        {
            if (dgMarket.SelectedItem == null || cmbMarketChar.SelectedValue == null) return;
            
            DataRowView row = (DataRowView)dgMarket.SelectedItem;
            int market_id = Convert.ToInt32(row["market_id"]);
            int item_id = Convert.ToInt32(row["item_id"]);
            int price = Convert.ToInt32(row["price"]);
            int stock = Convert.ToInt32(row["stock"]);
            string itemName = row["ItemName"].ToString();

            int cid = Convert.ToInt32(cmbMarketChar.SelectedValue);
            long gold = Convert.ToInt64(dbManager.ExecuteScalar("SELECT gold FROM Characters WHERE character_id = @cid", new Dictionary<string, object> { {"@cid", cid} }));

            if (gold < price)
            {
                MessageBox.Show("Not enough gold!", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                List<string> queries = new List<string> {
                    "UPDATE Characters SET gold = gold - @price WHERE character_id = @cid",
                    "UPDATE Market_Items SET stock = stock - 1 WHERE market_id = @mid",
                    "INSERT INTO Inventory (character_id, item_id, quantity, is_equipped) VALUES (@cid, @iid, 1, 0)",
                    "INSERT INTO Market_Transactions (character_id, item_id, price_paid) VALUES (@cid, @iid, @price)"
                };
                List<Dictionary<string, object>> prms = new List<Dictionary<string, object>> {
                    new Dictionary<string, object> { {"@price", price}, {"@cid", cid} },
                    new Dictionary<string, object> { {"@mid", market_id} },
                    new Dictionary<string, object> { {"@cid", cid}, {"@iid", item_id} },
                    new Dictionary<string, object> { {"@cid", cid}, {"@iid", item_id}, {"@price", price} }
                };

                dbManager.ExecuteTransaction(queries, prms);
                
                // Yeni altın miktarını hesapla ve ekranda yazdır
                long newGold = gold - price;
                lblMarketGold.Text = "Gold: " + newGold;
                
                MessageBox.Show($"Successfully bought {itemName}!\nSpent: {price} Gold\nRemaining: {newGold} Gold", 
                                "Purchase Successful", MessageBoxButton.OK, MessageBoxImage.Information);
                
                LoadMarketItems(); // Stokları yenile
                LoadCharacters();  // Karakter listesindeki altını yenile
            }
            catch (Exception ex) { MessageBox.Show("Transaction failed: " + ex.Message); }
        }

        // --- ADMIN ITEM EDITOR ---
        private void BtnAdminAddItem_Click(object sender, RoutedEventArgs e)
        {
            string name = txtItemName.Text.Trim();
            if (string.IsNullOrEmpty(name)) return;

            string rarity = cmbItemAddRarity.SelectedItem != null ? ((System.Windows.Controls.ComboBoxItem)cmbItemAddRarity.SelectedItem).Content.ToString() : "Common";
            string slot = cmbItemAddSlot.SelectedItem != null ? ((System.Windows.Controls.ComboBoxItem)cmbItemAddSlot.SelectedItem).Content.ToString() : "None";
            
            int atk = int.TryParse(txtItemAtk.Text, out int a) ? a : 0;
            int def = int.TryParse(txtItemDef.Text, out int d) ? d : 0;
            int val = int.TryParse(txtItemValue.Text, out int v) ? v : 100;

            try
            {
                // Rarity'ye göre otomatik stat bonus değerleri
                Random rnd = new Random();
                int bonusStr = 0, bonusAgi = 0, bonusInt = 0;
                switch (rarity)
                {
                    case "Common":    bonusStr = rnd.Next(1, 4);  bonusAgi = rnd.Next(1, 4);  bonusInt = rnd.Next(1, 4);  break;
                    case "Uncommon":  bonusStr = rnd.Next(3, 8);  bonusAgi = rnd.Next(3, 8);  bonusInt = rnd.Next(3, 8);  break;
                    case "Rare":      bonusStr = rnd.Next(6, 12); bonusAgi = rnd.Next(6, 12); bonusInt = rnd.Next(6, 12); break;
                    case "Epic":      bonusStr = rnd.Next(12, 22);bonusAgi = rnd.Next(12, 22);bonusInt = rnd.Next(12, 22);break;
                    case "Legendary": bonusStr = rnd.Next(25, 40);bonusAgi = rnd.Next(25, 40);bonusInt = rnd.Next(25, 40);break;
                }

                string query = "INSERT INTO Items (name, description, rarity, slot_type, base_attack, base_defence, value, stat_bonus_str, stat_bonus_agi, stat_bonus_int) VALUES (@name, 'Admin created item', @rar, @slot, @atk, @def, @val, @bstr, @bagi, @bint)";
                dbManager.ExecuteNonQuery(query, new Dictionary<string, object> { 
                    {"@name", name}, {"@rar", rarity}, {"@slot", slot}, {"@atk", atk}, {"@def", def}, {"@val", val},
                    {"@bstr", bonusStr}, {"@bagi", bonusAgi}, {"@bint", bonusInt}
                });
                LoadItems();
                lblAdminItemMsg.Text = $"Item created! (STR+{bonusStr}, AGI+{bonusAgi}, INT+{bonusInt})";
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void BtnAdminMarket_Click(object sender, RoutedEventArgs e)
        {
            if (dgItems.SelectedItem == null)
            {
                MessageBox.Show("Please select an item from the datagrid above first.");
                return;
            }
            
            DataRowView row = (DataRowView)dgItems.SelectedItem;
            int item_id = Convert.ToInt32(row["item_id"]);
            int val = Convert.ToInt32(row["value"]);

            try
            {
                string query = "INSERT INTO Market_Items (item_id, price, stock, is_available) VALUES (@iid, @price, 10, 1)";
                dbManager.ExecuteNonQuery(query, new Dictionary<string, object> { {"@iid", item_id}, {"@price", val * 2} });
                lblAdminItemMsg.Text = "Item added to market (Stock: 10, Price: " + (val*2) + ")";
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void BtnAdminDeleteItem_Click(object sender, RoutedEventArgs e)
        {
            if (dgItems.SelectedItem == null)
            {
                MessageBox.Show("Please select an item from the datagrid to delete.");
                return;
            }

            DataRowView row = (DataRowView)dgItems.SelectedItem;
            int item_id = Convert.ToInt32(row["item_id"]);
            string name = row["name"].ToString();

            if (MessageBox.Show($"Are you sure you want to permanently delete the item '{name}'?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    dbManager.ExecuteNonQuery("DELETE FROM Items WHERE item_id = @iid", new Dictionary<string, object> { { "@iid", item_id } });
                    lblAdminItemMsg.Text = $"Item '{name}' deleted.";
                    LoadItems();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error deleting item: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }


        // --- ITEMS DB ---
        private void LoadItems(string search = "", string rarity = "All")
        {
            string query = "SELECT item_id, name, rarity, slot_type, base_attack, base_defence, stat_bonus_str AS BonusSTR, stat_bonus_agi AS BonusAGI, stat_bonus_int AS BonusINT, value FROM Items WHERE 1=1";
            var param = new Dictionary<string, object>();

            if (!string.IsNullOrEmpty(search))
            {
                query += " AND name LIKE @search";
                param.Add("@search", "%" + search + "%");
            }

            if (rarity != "All" && !string.IsNullOrEmpty(rarity))
            {
                query += " AND rarity = @rarity";
                param.Add("@rarity", rarity);
            }

            try
            {
                dgItems.ItemsSource = dbManager.ExecuteQuery(query, param).DefaultView;
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void BtnFilterItems_Click(object sender, RoutedEventArgs e)
        {
            string rarity = "All";
            if (cmbItemRarity.SelectedItem != null)
                rarity = ((System.Windows.Controls.ComboBoxItem)cmbItemRarity.SelectedItem).Content.ToString();
            LoadItems(txtSearchItem.Text.Trim(), rarity);
        }

        // --- ADMIN USERS ---
        private void LoadUsers(string searchQuery = "")
        {
            try
            {
                string query = "SELECT user_id, username, role, created_at, last_active FROM Users WHERE 1=1";
                var parameters = new Dictionary<string, object>();

                if (!string.IsNullOrEmpty(searchQuery))
                {
                    if (int.TryParse(searchQuery, out int idResult))
                    {
                        query += " AND (user_id = @id OR username LIKE @search)";
                        parameters.Add("@id", idResult);
                    }
                    else
                    {
                        query += " AND username LIKE @search";
                    }
                    parameters.Add("@search", "%" + searchQuery + "%");
                }

                dgUsers.ItemsSource = dbManager.ExecuteQuery(query, parameters).DefaultView;
                btnDeleteUser.IsEnabled = false;
            }
            catch (Exception ex) { MessageBox.Show("Error loading users: " + ex.Message); }
        }

        private void BtnSearchAdminUser_Click(object sender, RoutedEventArgs e)
        {
            LoadUsers(txtSearchAdminUser.Text.Trim());
        }

        private void DgUsers_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            btnDeleteUser.IsEnabled = dgUsers.SelectedItem != null;
        }

        private void BtnDeleteUser_Click(object sender, RoutedEventArgs e)
        {
            if (dgUsers.SelectedItem == null) return;
            DataRowView row = (DataRowView)dgUsers.SelectedItem;
            int uid = Convert.ToInt32(row["user_id"]);
            
            if (uid == currentUserId)
            {
                MessageBox.Show("You cannot ban yourself!", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (MessageBox.Show($"Are you sure you want to BAN (delete) user '{row["username"]}'?", "Confirm Ban", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    dbManager.ExecuteNonQuery("DELETE FROM Users WHERE user_id = @uid", new Dictionary<string, object> { {"@uid", uid} });
                    LoadUsers();
                }
                catch (Exception ex) { MessageBox.Show("Error banning user: " + ex.Message); }
            }
        }

        // --- ADMIN LOOT EDITOR ---
        private void LoadLootEditorData()
        {
            try
            {
                string sql = @"
                    SELECT lt.loot_id, e.name AS Enemy, i.name AS Item, lt.drop_chance, lt.min_quantity, lt.max_quantity
                    FROM Loot_Tables lt
                    LEFT JOIN Enemies e ON lt.enemy_id = e.enemy_id
                    LEFT JOIN Items i ON lt.item_id = i.item_id";
                dgLootTables.ItemsSource = dbManager.ExecuteQuery(sql).DefaultView;

                cmbLootEnemy.ItemsSource = dbManager.ExecuteQuery("SELECT enemy_id, name FROM Enemies").DefaultView;
                cmbLootItem.ItemsSource = dbManager.ExecuteQuery("SELECT item_id, name FROM Items").DefaultView;
            }
            catch (Exception ex) { MessageBox.Show("Error loading loot data: " + ex.Message); }
        }

        private void BtnAddLootRule_Click(object sender, RoutedEventArgs e)
        {
            if (cmbLootEnemy.SelectedValue == null || cmbLootItem.SelectedValue == null) return;
            int eid = Convert.ToInt32(cmbLootEnemy.SelectedValue);
            int iid = Convert.ToInt32(cmbLootItem.SelectedValue);
            
            string chanceStr = txtDropChance.Text.Replace(',', '.');
            float chance = float.TryParse(chanceStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out float c) ? c : 0.5f;
            
            int min = int.TryParse(txtMinQty.Text, out int mi) ? mi : 1;
            int max = int.TryParse(txtMaxQty.Text, out int ma) ? ma : 1;

            try
            {
                dbManager.ExecuteNonQuery("INSERT INTO Loot_Tables (enemy_id, item_id, drop_chance, min_quantity, max_quantity) VALUES (@e, @i, @c, @min, @max)",
                    new Dictionary<string, object> { {"@e", eid}, {"@i", iid}, {"@c", chance}, {"@min", min}, {"@max", max} });
                LoadLootEditorData();
                MessageBox.Show("Drop rule added successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { MessageBox.Show("Error adding rule: " + ex.Message); }
        }

        private void BtnDeleteLootRule_Click(object sender, RoutedEventArgs e)
        {
            if (dgLootTables.SelectedItem == null) return;
            DataRowView row = (DataRowView)dgLootTables.SelectedItem;
            int lid = Convert.ToInt32(row["loot_id"]);

            try
            {
                dbManager.ExecuteNonQuery("DELETE FROM Loot_Tables WHERE loot_id = @id", new Dictionary<string, object> { {"@id", lid} });
                LoadLootEditorData();
            }
            catch (Exception ex) { MessageBox.Show("Error deleting rule: " + ex.Message); }
        }

        // --- QUERIES ---
        private void BtnExecuteQuery_Click(object sender, RoutedEventArgs e)
        {
            if (cmbQueries.SelectedItem == null) return;
            string selected = ((System.Windows.Controls.ComboBoxItem)cmbQueries.SelectedItem).Content.ToString();
            
            string query = "";
            if (selected.Contains("Q1"))
            {
                query = @"SELECT u.username, c.name AS character_name, c.level,
                          (c.strength * 2 + c.agility + c.intelligence) AS combat_power, c.gold,
                          RANK() OVER (ORDER BY (c.strength * 2 + c.agility + c.intelligence) DESC) AS power_rank
                          FROM Characters c JOIN Users u ON c.user_id = u.user_id
                          ORDER BY power_rank LIMIT 10;";
            }
            else if (selected.Contains("Q2"))
            {
                query = @"SELECT e.name AS enemy_name, e.enemy_type, i.name AS item_name,
                          i.rarity, lt.drop_chance, lt.min_quantity, lt.max_quantity, lt.gold_amount
                          FROM Loot_Tables lt JOIN Enemies e ON lt.enemy_id = e.enemy_id
                          LEFT JOIN Items i ON lt.item_id = i.item_id
                          ORDER BY e.name, lt.drop_chance DESC LIMIT 50;";
            }
            else if (selected.Contains("Q3"))
            {
                query = @"SELECT s.name AS skill_name, s.req_level,
                          COUNT(cs.character_skill_id) AS total_assigned,
                          SUM(CASE WHEN cs.is_unlocked THEN 1 ELSE 0 END) AS total_unlocked,
                          ROUND(SUM(CASE WHEN cs.is_unlocked THEN 1 ELSE 0 END) * 100.0 / NULLIF(COUNT(cs.character_skill_id),0), 2) AS unlock_rate_pct
                          FROM Skills s LEFT JOIN Character_Skills cs ON s.skill_id = cs.skill_id
                          GROUP BY s.skill_id, s.name, s.req_level ORDER BY unlock_rate_pct ASC LIMIT 50;";
            }
            else if (selected.Contains("Q4"))
            {
                query = @"SELECT c.name AS character_name, c.level, c.gold,
                          SUM(i.value * inv.quantity * CASE i.rarity
                            WHEN 'Common' THEN 1.0 WHEN 'Uncommon' THEN 1.5
                            WHEN 'Rare' THEN 2.5 WHEN 'Epic' THEN 4.0 WHEN 'Legendary' THEN 8.0 ELSE 1.0
                          END) AS inventory_value
                          FROM Characters c JOIN Inventory inv ON c.character_id = inv.character_id
                          JOIN Items i ON inv.item_id = i.item_id
                          GROUP BY c.character_id, c.name, c.level, c.gold ORDER BY inventory_value DESC LIMIT 50;";
            }
            else if (selected.Contains("Q5"))
            {
                query = @"SELECT c.name AS character_name, s.name AS unlocked_skill, sp2.name AS missing_prereq
                          FROM Character_Skills cs JOIN Characters c ON cs.character_id = c.character_id
                          JOIN Skills s ON cs.skill_id = s.skill_id
                          JOIN Skill_Prerequisites sp ON s.skill_id = sp.skill_id
                          JOIN Skills sp2 ON sp.prerequisite_skill_id = sp2.skill_id
                          WHERE cs.is_unlocked = TRUE AND NOT EXISTS (
                            SELECT 1 FROM Character_Skills cs2
                            WHERE cs2.character_id = cs.character_id AND cs2.skill_id = sp.prerequisite_skill_id
                            AND cs2.is_unlocked = TRUE) LIMIT 50;";
            }
            else if (selected.Contains("Q6"))
            {
                query = @"SELECT slot_type, item_name, equip_count FROM (
                            SELECT i.slot_type, i.name AS item_name, COUNT(*) AS equip_count,
                              RANK() OVER (PARTITION BY i.slot_type ORDER BY COUNT(*) DESC) AS rnk
                            FROM Inventory inv JOIN Items i ON inv.item_id = i.item_id
                            WHERE inv.is_equipped = TRUE GROUP BY i.slot_type, i.item_id, i.name
                          ) ranked WHERE rnk = 1 ORDER BY slot_type;";
            }
            else if (selected.Contains("Q7"))
            {
                query = @"SELECT i.name AS item_name, i.rarity, mi.price, mi.stock,
                            COUNT(inv.inventory_id) AS owners,
                            ROUND(COUNT(inv.inventory_id) * 100.0 / (SELECT COUNT(*) FROM Characters), 2) AS ownership_pct
                          FROM Market_Items mi JOIN Items i ON mi.item_id = i.item_id
                          LEFT JOIN Inventory inv ON i.item_id = inv.item_id
                          WHERE mi.is_available = TRUE
                          GROUP BY mi.market_id, i.name, i.rarity, mi.price, mi.stock
                          ORDER BY ownership_pct DESC LIMIT 50;";
            }
            else if (selected.Contains("Q8"))
            {
                query = @"SELECT i.name AS item_name, i.rarity, COUNT(mt.transaction_id) AS total_sales, SUM(mt.price_paid) AS total_revenue
                          FROM Market_Transactions mt JOIN Items i ON mt.item_id = i.item_id
                          GROUP BY i.item_id, i.name, i.rarity ORDER BY total_sales DESC LIMIT 5; ";
            }

            if (!string.IsNullOrEmpty(query))
            {
                try
                {
                    dgQueryResults.ItemsSource = dbManager.ExecuteQuery(query).DefaultView;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error executing query: " + ex.Message);
                }
            }
        }
    }
}