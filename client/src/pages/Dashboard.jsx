import { useEffect, useState } from 'react';
import { useAuth } from '../context/AuthContext';
import { Link } from 'react-router-dom';
import { eventsAPI, registrationsAPI, usersAPI } from '../services/api';

const Dashboard = () => {
  const { user, isAdmin, isOrganizer, isAttendee } = useAuth();
  const [stats, setStats] = useState(null);
  const [loading, setLoading] = useState(true);
  const [recentEvents, setRecentEvents] = useState([]);
  const [tab, setTab] = useState('all'); // all | registered
  const [registeredEvents, setRegisteredEvents] = useState([]);

  useEffect(() => {
    fetchStats();
    fetchRecent();
    if (isAttendee) fetchRegistered();
  }, []);

  const fetchStats = async () => {
    try {
      if (isAdmin) {
        const response = await usersAPI.getAnalytics();
        setStats(response.data);
      } else if (isOrganizer) {
        const eventsResponse = await eventsAPI.getAll({});
        const myEvents = eventsResponse.data.filter((e) => e.organizerId === user.id);
        const totalRegistrations = myEvents.reduce(
          (sum, e) => sum + e.registrationCount,
          0
        );
        setStats({
          totalEvents: myEvents.length,
          totalRegistrations,
          upcomingEvents: myEvents.filter((e) => e.status === 'Upcoming').length,
        });
      } else if (isAttendee) {
        const registrationsResponse = await registrationsAPI.getMy();
        const registrations = registrationsResponse.data;
        setStats({
          registeredEvents: registrations.length,
          upcomingEvents: registrations.filter(
            (r) => r.event?.status === 'Upcoming' || r.event?.status === 'Approved'
          ).length,
          attendedEvents: registrations.filter((r) => r.status === 'Attended').length,
        });
      }
    } catch (error) {
      console.error('Failed to fetch stats:', error);
    } finally {
      setLoading(false);
    }
  };

  const fetchRecent = async () => {
    try {
      const res = await eventsAPI.getAll({});
      const sorted = [...res.data].sort((a,b) => new Date(b.createdAt) - new Date(a.createdAt));
      setRecentEvents(sorted.slice(0,4));
    } catch (e) {
      console.error('Failed to fetch recent events', e);
    }
  };

  const fetchRegistered = async () => {
    try {
      const res = await registrationsAPI.getMy();
      const events = res.data
        .map(r => r.event)
        .filter(Boolean)
        .sort((a,b) => new Date(b.createdAt) - new Date(a.createdAt));
      setRegisteredEvents(events);
    } catch (e) {
      console.error('Failed to fetch registered events', e);
    }
  };

  if (loading) {
    return <div className="text-center py-8">Loading...</div>;
  }

  return (
    <div>
      <h1 className="text-3xl font-bold text-gray-900 mb-6">
        Welcome back, {user?.name}!
      </h1>

      <div className="grid grid-cols-1 md:grid-cols-3 gap-6 mb-8">
        {isAdmin && stats && (
          <>
            <StatCard title="Total Users" value={stats.totalUsers} color="blue" />
            <StatCard title="Total Events" value={stats.totalEvents} color="green" />
            <StatCard title="Total Registrations" value={stats.totalRegistrations} color="purple" />
          </>
        )}

        {isOrganizer && stats && (
          <>
            <StatCard title="My Events" value={stats.totalEvents} color="blue" />
            <StatCard title="Total Registrations" value={stats.totalRegistrations} color="green" />
            <StatCard title="Upcoming Events" value={stats.upcomingEvents} color="purple" />
          </>
        )}

        {isAttendee && stats && (
          <>
            <StatCard title="Registered Events" value={stats.registeredEvents} color="blue" />
            <StatCard title="Upcoming Events" value={stats.upcomingEvents} color="green" />
            <StatCard title="Attended Events" value={stats.attendedEvents} color="purple" />
          </>
        )}
      </div>

      <div className="bg-white shadow rounded-lg p-6 mb-8">
        <div className="flex items-center justify-between mb-4">
          <h2 className="text-xl font-semibold">Recent Events</h2>
          {isAttendee && (
            <div className="flex gap-2 text-sm">
              <button
                className={`px-3 py-1 rounded ${tab==='all' ? 'bg-blue-600 text-white' : 'bg-gray-100 text-gray-700'}`}
                onClick={() => setTab('all')}
              >
                All
              </button>
              <button
                className={`px-3 py-1 rounded ${tab==='registered' ? 'bg-blue-600 text-white' : 'bg-gray-100 text-gray-700'}`}
                onClick={() => setTab('registered')}
              >
                Registered
              </button>
            </div>
          )}
        </div>

        {tab === 'registered' && isAttendee ? (
          registeredEvents.length === 0 ? (
            <div className="text-gray-500">You have not registered for any events yet.</div>
          ) : (
            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-4">
              {registeredEvents.map((event) => (
                <EventCard key={event.id} event={event} />
              ))}
            </div>
          )
        ) : (
          recentEvents.length === 0 ? (
            <div className="text-gray-500">No recent events</div>
          ) : (
            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-4">
              {recentEvents.map((event) => (
                <EventCard key={event.id} event={event} />
              ))}
            </div>
          )
        )}
      </div>

      <div className="bg-white shadow rounded-lg p-6">
        <h2 className="text-xl font-semibold mb-4">Quick Actions</h2>
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
          {isAdmin && (
            <>
              <Link
                to="/users"
                className="p-4 border rounded-lg hover:bg-gray-50 transition"
              >
                <h3 className="font-semibold">Manage Users</h3>
                <p className="text-sm text-gray-600">Add, edit, or delete users</p>
              </Link>
              <Link
                to="/events"
                className="p-4 border rounded-lg hover:bg-gray-50 transition"
              >
                <h3 className="font-semibold">View All Events</h3>
                <p className="text-sm text-gray-600">Approve or manage events</p>
              </Link>
              <Link
                to="/reports"
                className="p-4 border rounded-lg hover:bg-gray-50 transition"
              >
                <h3 className="font-semibold">Generate Reports</h3>
                <p className="text-sm text-gray-600">Download analytics reports</p>
              </Link>
            </>
          )}

          {isOrganizer && (
            <>
              <Link
                to="/create-event"
                className="p-4 border rounded-lg hover:bg-gray-50 transition"
              >
                <h3 className="font-semibold">Create New Event</h3>
                <p className="text-sm text-gray-600">Add a new event</p>
              </Link>
              <Link
                to="/my-events"
                className="p-4 border rounded-lg hover:bg-gray-50 transition"
              >
                <h3 className="font-semibold">My Events</h3>
                <p className="text-sm text-gray-600">Manage your events</p>
              </Link>
            </>
          )}

          {isAttendee && (
            <>
              <Link
                to="/events"
                className="p-4 border rounded-lg hover:bg-gray-50 transition"
              >
                <h3 className="font-semibold">Browse Events</h3>
                <p className="text-sm text-gray-600">Discover upcoming events</p>
              </Link>
              <Link
                to="/my-events"
                className="p-4 border rounded-lg hover:bg-gray-50 transition"
              >
                <h3 className="font-semibold">My Events</h3>
                <p className="text-sm text-gray-600">View registered events</p>
              </Link>
            </>
          )}
        </div>
      </div>
    </div>
  );
};

const StatCard = ({ title, value, color }) => {
  const colorClasses = {
    blue: 'bg-blue-500',
    green: 'bg-green-500',
    purple: 'bg-purple-500',
  };

  return (
    <div className="bg-white rounded-lg shadow p-6">
      <div className={`${colorClasses[color]} w-12 h-12 rounded-lg flex items-center justify-center mb-4`}>
        <span className="text-white text-2xl font-bold">{value}</span>
      </div>
      <h3 className="text-lg font-semibold text-gray-700">{title}</h3>
    </div>
  );
};

const EventCard = ({ event }) => {
  return (
    <Link
      to={`/event/${event.id}`}
      className="bg-white rounded-lg shadow hover:shadow-lg transition overflow-hidden"
    >
      <div className="w-full aspect-[16/9] bg-gray-100 relative">
        {event.bannerUrl ? (
          <img src={event.bannerUrl} alt={event.title} className="absolute inset-0 w-full h-full object-cover object-center" />
        ) : (
          <div className="absolute inset-0 flex items-center justify-center text-gray-400">
            <span className="text-sm">No image</span>
          </div>
        )}
      </div>
      <div className="p-3">
        <div className="flex justify-between items-start mb-1">
          <h3 className="text-sm font-semibold text-gray-900 line-clamp-1">{event.title}</h3>
          <span className={`px-2 py-0.5 text-[10px] rounded ${
            event.status === 'Approved' || event.status === 'Upcoming' ? 'bg-green-100 text-green-800' :
            event.status === 'Ongoing' ? 'bg-blue-100 text-blue-800' : 'bg-gray-100 text-gray-800'}`}
          >
            {event.status}
          </span>
        </div>
        <p className="text-xs text-gray-600 line-clamp-2">{event.description}</p>
      </div>
    </Link>
  );
};

export default Dashboard;

