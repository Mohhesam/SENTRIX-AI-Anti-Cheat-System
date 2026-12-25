// SENTRIX AI: writes gameplay data for the anti-cheat app.
// Included once, by clientgame.cpp. Files go to the "data" folder:
//   telemetry.csv           five rows per second, used by the model
//   events_<player>.csv     kills, headshots and deaths
//   matches_<player>.csv    one row per finished match

#include <stdio.h>
#include <stdlib.h>
#include <time.h>

namespace sentrix
{
    const int SAMPLE_MILLIS = 200;

    string username = "";
    string matchid = "";
    string matchmap = "";
    string matchdate = "";
    string matchweapon = "";
    int eventcount = 0;
    int startmillis = 0;
    int endmillis = 0;
    bool playing = false;
    bool hadopponent = false;

    int lastsample = 0;
    float lastyaw = 0, lastpitch = 0;
    vec lastpos(0, 0, 0);
    bool hasposition = false;

    // The desktop app writes the name before it starts the game.
    const char *player()
    {
        if(username[0]) return username;

        FILE *f = fopen("data/current_user.txt", "r");
        if(f)
        {
            char name[32] = "";
            if(fgets(name, sizeof(name), f)) name[strcspn(name, "\r\n")] = '\0';
            fclose(f);

            // The name becomes part of a file name, so nothing else is allowed in it.
            bool valid = name[0] != '\0';
            for(const char *c = name; *c; c++) if(!isalnum((uchar)*c) && *c != '_') valid = false;
            if(valid) copystring(username, name);
        }
        if(!username[0]) copystring(username, "unknown");
        return username;
    }

    FILE *append(const char *path, const char *header)
    {
        FILE *f = fopen(path, "a");
        if(!f) return NULL;
        fseek(f, 0, SEEK_END);
        if(ftell(f) == 0) fprintf(f, "%s\n", header);
        return f;
    }

    const char *weaponname(int gun)
    {
        return valid_weapon(gun) ? gunnames[gun] : "unknown";
    }

    float angledifference(float a, float b)
    {
        float diff = fabs(a - b);
        return diff > 180.0f ? 360.0f - diff : diff;
    }

    // 9999 means there is nobody else in the match. The model skips those rows.
    float nearestplayer()
    {
        float nearest = 9999.0f;
        loopv(players) if(players[i]) nearest = min(nearest, players[i]->o.dist(player1->o));
        return nearest;
    }

    void finishmatch()
    {
        // The game also loads maps for its menu. Those have no opponent, so they are not matches.
        if(playing && hadopponent)
        {
            defformatstring(path)("data/matches_%s.csv", player());
            FILE *f = append(path, "match_id,player_id,class,cheat_type,video_filename,video_path,map_name,primary_weapon,duration_sec,fps,resolution,recording_date,collector_name,notes");
            if(f)
            {
                fprintf(f, "%s,%s,unlabeled,unlabeled,,,%s,%s,%.2f,,,%s,,\n", matchid, player(), matchmap,
                    matchweapon, (endmillis - startmillis) / 1000.0f, matchdate);
                fclose(f);
            }
        }
        playing = false;
    }

    void beginmatch(int now)
    {
        time_t t = time(NULL);
        tm *local = localtime(&t);
        char stamp[32], date[32];
        strftime(stamp, sizeof(stamp), "%Y%m%d_%H%M%S", local);
        strftime(date, sizeof(date), "%Y-%m-%d %H:%M:%S", local);

        formatstring(matchid)("M%s_%03d", stamp, now % 1000);
        copystring(matchdate, date);
        copystring(matchmap, behindpath(getclientmap()));
        copystring(matchweapon, weaponname(player1->gunselect));
        startmillis = endmillis = now;
        eventcount = 0;
        hadopponent = false;
        playing = true;

        // Closing the game ends the last match.
        static bool registered = false;
        if(!registered) atexit(finishmatch);
        registered = true;
    }

    void sample(int now)
    {
        if(!hasposition)
        {
            lastyaw = player1->yaw;
            lastpitch = player1->pitch;
            lastpos = player1->o;
            hasposition = true;
        }

        if(!playing && player1->state == CS_ALIVE) beginmatch(now);
        if(now - lastsample < SAMPLE_MILLIS) return;

        float yawspeed = angledifference(player1->yaw, lastyaw);
        float deltapitch = player1->pitch - lastpitch;
        float nearest = nearestplayer();

        static FILE *f = append("data/telemetry.csv", "timestampSec,isShooting,playerPosX,playerPosY,playerPosZ,aimYawSpeed,aimPitchSpeed,moveSpeed,deltaYaw,deltaPitch,health,weaponId,isOnGround,distanceToNearestEnemy");
        if(f && playing)
        {
            fprintf(f, "%.2f,%d,%.2f,%.2f,%.2f,%.2f,%.2f,%.2f,%.2f,%.2f,%d,%d,%d,%.2f\n",
                now / 1000.0f, player1->attacking ? 1 : 0,
                player1->o.x, player1->o.y, player1->o.z,
                yawspeed, fabs(deltapitch), player1->o.dist(lastpos),
                yawspeed, deltapitch,
                max(0, player1->health), player1->gunselect, player1->onfloor ? 1 : 0, nearest);
            fflush(f);
        }

        if(nearest < 9999.0f) hadopponent = true;
        if(!intermission) endmillis = now;
        if(player1->state == CS_ALIVE) copystring(matchweapon, weaponname(player1->gunselect));

        lastyaw = player1->yaw;
        lastpitch = player1->pitch;
        lastpos = player1->o;
        lastsample = now;
    }

    void writeevent(const char *type, int gun, int target)
    {
        defformatstring(path)("data/events_%s.csv", player());
        FILE *f = append(path, "event_id,match_id,player_id,event_type,event_timestamp_sec,weapon,target_id,source,notes");
        if(!f) return;
        fprintf(f, "E_%s_%03d,%s,%s,%s,%.2f,%s,%d,game_hook,\n", matchid, eventcount++, matchid, player(),
            type, lastmillis / 1000.0f, weaponname(gun), target);
        fclose(f);
    }

    void kill(playerent *victim, playerent *killer, bool gib, int gun)
    {
        if(!playing) return;
        if(killer == player1 && victim != player1)
        {
            writeevent("kill", gun, victim->clientnum);
            // The game sets gib for a sniper kill only when the shot hit the head.
            if(gun == GUN_SNIPER && gib) writeevent("headshot", gun, victim->clientnum);
        }
        if(victim == player1) writeevent("death", gun, killer->clientnum);
    }
}
