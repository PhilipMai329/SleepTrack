// Affichage d'une page qui plante.
import { Component } from 'react';
import { useLocation } from 'react-router';
import { ServerErrorPage } from '../pages/public/InfoPages.jsx';

class Boundary extends Component {
  constructor(props) {
    super(props);
    this.state = { error: null };
  }

  static getDerivedStateFromError(error) {
    return { error };
  }

  componentDidUpdate(previous) {
    if (previous.resetKey !== this.props.resetKey && this.state.error) this.setState({ error: null });
  }

  render() {
    if (this.state.error) {
      return <ServerErrorPage requestId={this.state.error.body?.traceId} onRetry={() => this.setState({ error: null })} />;
    }
    return this.props.children;
  }
}

export default function ErrorBoundary({ children }) {
  const location = useLocation();
  return <Boundary resetKey={location.pathname}>{children}</Boundary>;
}
