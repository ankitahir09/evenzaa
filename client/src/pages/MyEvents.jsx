import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { eventsAPI, registrationsAPI } from '../services/api';

const MyEvents = () => {
  const { user, isOrganizer, isAttendee } = useAuth();
  const [events, setEvents] = useState([]);
  const [registrations, setRegistrations] = useState([]);
  const [loading, setLoading] = useState(true);
  const [filter, setFilter] = useState('all'); // all, upcoming, past, registered

  const fetchMyEvents = async () => {
    try {
      setLoading(true);
      const response = await eventsAPI.getAll({});
      let myEvents = response.data.filter((e) => e.organizerId === user.id);

      if (filter === 'upcoming') {
        myEvents = myEvents.filter(
          (e) => e.status === 'Upcoming' || e.status === 'Approved'
        );
      } else if (filter === 'past') {
        myEvents = myEvents.filter(
          (e) => e.status === 'Completed' || new Date(e.eventDateTime) < new Date()
        );
      }

      setEvents(myEvents);
    } catch (error) {
      console.error('Failed to fetch events:', error);
    } finally {
      setLoading(false);
    }
  };

  const fetchMyRegistrations = async () => {
    try {
      setLoading(true);
      const response = await registrationsAPI.getMy();
      let registrationsData = response.data;

      if (filter === 'upcoming') {
        registrationsData = registrationsData.filter(
          (r) => r.event && (r.event.status === 'Upcoming' || r.event.status === 'Approved')
        );
      } else if (filter === 'past') {
        registrationsData = registrationsData.filter(
          (r) =>
            r.event &&
            (r.event.status === 'Completed' || new Date(r.event.eventDateTime) < new Date())
        );
      } else if (filter === 'registered') {
        registrationsData = registrationsData.filter((r) => r.status === 'Approved');
      }

      setRegistrations(registrationsData);
    } catch (error) {
      console.error('Failed to fetch registrations:', error);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    if (isOrganizer && user) {
      fetchMyEvents();
    } else if (isAttendee && user) {
      fetchMyRegistrations();
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [filter, user, isOrganizer, isAttendee]);

  if (loading) {
    return <div className="text-center py-8">Loading...</div>;
  }

  return (
    <div>
      <div className="flex justify-between items-center mb-6">
        <h1 className="text-3xl font-bold text-gray-900">My Events</h1>
        {isOrganizer && (
          <Link
            to="/create-event"
            className="px-4 py-2 bg-blue-600 text-white rounded-lg hover:bg-blue-700"
          >
            Create Event
          </Link>
        )}
      </div>

      {/* Filter Tabs */}
      <div className="mb-6 flex space-x-4 border-b">
        <button
          onClick={() => setFilter('all')}
          className={`px-4 py-2 font-medium ${
            filter === 'all'
              ? 'border-b-2 border-blue-600 text-blue-600'
              : 'text-gray-500 hover:text-gray-700'
          }`}
        >
          All
        </button>
        <button
          onClick={() => setFilter('upcoming')}
          className={`px-4 py-2 font-medium ${
            filter === 'upcoming'
              ? 'border-b-2 border-blue-600 text-blue-600'
              : 'text-gray-500 hover:text-gray-700'
          }`}
        >
          Upcoming
        </button>
        <button
          onClick={() => setFilter('past')}
          className={`px-4 py-2 font-medium ${
            filter === 'past'
              ? 'border-b-2 border-blue-600 text-blue-600'
              : 'text-gray-500 hover:text-gray-700'
          }`}
        >
          Past
        </button>
        {isAttendee && (
          <button
            onClick={() => setFilter('registered')}
            className={`px-4 py-2 font-medium ${
              filter === 'registered'
                ? 'border-b-2 border-blue-600 text-blue-600'
                : 'text-gray-500 hover:text-gray-700'
            }`}
          >
            Registered
          </button>
        )}
      </div>

      {/* Events List */}
      {isOrganizer && (
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
          {events.length === 0 ? (
            <div className="col-span-full text-center py-8 text-gray-500">
              No events found
            </div>
          ) : (
            events.map((event) => (
              <Link
                key={event.id}
                to={`/event/${event.id}`}
                className="bg-white rounded-lg shadow hover:shadow-lg transition overflow-hidden"
              >
                {event.bannerUrl && (
                  <img
                    src={event.bannerUrl}
                    alt={event.title}
                    className="w-full h-48 object-cover"
                  />
                )}
                <div className="p-4">
                  <div className="flex justify-between items-start mb-2">
                    <h3 className="text-lg font-semibold text-gray-900">{event.title}</h3>
                    <span
                      className={`px-2 py-1 text-xs rounded ${
                        event.status === 'Approved' || event.status === 'Upcoming'
                          ? 'bg-green-100 text-green-800'
                          : event.status === 'Pending'
                          ? 'bg-yellow-100 text-yellow-800'
                          : 'bg-gray-100 text-gray-800'
                      }`}
                    >
                      {event.status}
                    </span>
                  </div>
                  <p className="text-sm text-gray-600 mb-2 line-clamp-2">
                    {event.description}
                  </p>
                  <div className="text-sm text-gray-500">
                    <p>
                      <span className="font-semibold">Date:</span>{' '}
                      {new Date(event.eventDateTime).toLocaleDateString()}
                    </p>
                    <p>
                      <span className="font-semibold">Registrations:</span> {event.registrationCount}
                      {event.participantLimit && ` / ${event.participantLimit}`}
                    </p>
                  </div>
                </div>
              </Link>
            ))
          )}
        </div>
      )}

      {isAttendee && (
        <div className="space-y-4">
          {registrations.length === 0 ? (
            <div className="text-center py-8 text-gray-500">No registrations found</div>
          ) : (
            registrations.map((registration) => (
              <Link
                key={registration.id}
                to={`/event/${registration.eventId}`}
                className="block bg-white rounded-lg shadow hover:shadow-lg transition p-6"
              >
                <div className="flex justify-between items-start">
                  <div className="flex-1">
                    {registration.event ? (
                      <>
                        <h3 className="text-lg font-semibold text-gray-900 mb-2">
                          {registration.event.title}
                        </h3>
                        <p className="text-sm text-gray-600 mb-3">
                          {registration.event.description}
                        </p>
                        <div className="text-sm text-gray-500 space-y-1">
                          <p>
                            <span className="font-semibold">Date:</span>{' '}
                            {new Date(registration.event.eventDateTime).toLocaleString()}
                          </p>
                          <p>
                            <span className="font-semibold">Venue:</span> {registration.event.venue}
                          </p>
                          <p>
                            <span className="font-semibold">Registered:</span>{' '}
                            {new Date(registration.registeredAt).toLocaleString()}
                          </p>
                        </div>
                      </>
                    ) : (
                      <p>Event information unavailable</p>
                    )}
                  </div>
                  <div className="ml-4">
                    <span
                      className={`px-3 py-1 text-xs rounded font-semibold ${
                        registration.status === 'Approved' || registration.status === 'Attended'
                          ? 'bg-green-100 text-green-800'
                          : registration.status === 'Pending'
                          ? 'bg-yellow-100 text-yellow-800'
                          : 'bg-red-100 text-red-800'
                      }`}
                    >
                      {registration.status}
                    </span>
                  </div>
                </div>
              </Link>
            ))
          )}
        </div>
      )}
    </div>
  );
};

export default MyEvents;

